using System;
using System.Collections.Generic;
using System.Linq;

namespace ArthurCoeurDePierre
{
    public enum CampaignPhase
    {
        MapChoice = 0,
        InCombat = 1,
        PostCombatReward = 2,
        BossRelicChoice = 3,
        Merchant = 4,
        Event = 5,
        Bivouac = 6,
        EpilogueVictory = 7,
        DefeatSummary = 8
    }

    public enum HaltNodeKind
    {
        Ordinary1,
        Event,
        Merchant,
        Ordinary2,
        Elite,
        Bivouac,
        Boss
    }

    public enum RewardOptionKind
    {
        AddCard,
        UpgradeSpecificCard,
        FallbackGold4
    }

    public sealed class RewardOption
    {
        public RewardOptionKind Kind { get; set; }
        public string CardDefId { get; set; }
        public string TargetDeckInstanceUid { get; set; }
        public int GoldAmount { get; set; }
        public bool Claimed { get; set; }
    }

    public sealed class MerchantState
    {
        public string NeutralCardId { get; set; }
        public bool NeutralSold { get; set; }
        public string RivalCardId { get; set; }
        public bool RivalSold { get; set; }
        public bool RemovalUsed { get; set; }
        public bool UpgradeUsed { get; set; }
        public bool TicketDiscountUsedThisVisit { get; set; }
    }

    public sealed class EventState
    {
        public ChampionId Territory { get; set; }
        public string OfferedRivalCardId { get; set; }
        public List<string> CanalPreviewCardIds { get; set; }

        public EventState()
        {
            CanalPreviewCardIds = new List<string>();
        }
    }

    public sealed class CampaignRun
    {
        public string RunId { get; set; }
        public ulong MasterSeed { get; set; }
        public DeterministicRng Rng { get; set; }

        public ChampionId Hero { get; set; }
        public BotDifficulty Difficulty { get; set; }
        public List<ChampionId> RivalOrder { get; set; } // length 3 (Act 1, Act 2, Act 3)

        public int ActNumber { get; set; }   // 1..3
        public int HaltNumber { get; set; }  // 1..5
        public CampaignPhase Phase { get; set; }
        public HaltNodeKind CurrentNode { get; set; }

        public int HeartHp { get; set; }
        public int MaxHeartHp { get; set; }
        public int Gold { get; set; }
        public List<DeckCardInstance> Deck { get; set; }
        public List<RelicId> Relics { get; set; }
        public List<string> PathHistory { get; set; }

        public string ReservedCardDefId { get; set; }

        // Persisted offers for current node
        public List<RewardOption> CurrentRewards { get; set; }
        public List<RelicId> BossRelicChoices { get; set; }
        public MerchantState CurrentMerchant { get; set; }
        public EventState CurrentEvent { get; set; }

        // Metrics
        public int CombatsWon { get; set; }
        public int TotalTurnsPlayed { get; set; }
        public int CombatsEndedByFissure { get; set; }
        public Dictionary<string, int> CardsPlayedTotal { get; set; }
        public string DefeatReason { get; set; }
        public bool ResultRecordedInProfile { get; set; }

        public CampaignRun()
        {
            RivalOrder = new List<ChampionId>();
            Deck = new List<DeckCardInstance>();
            Relics = new List<RelicId>();
            PathHistory = new List<string>();
            CurrentRewards = new List<RewardOption>();
            BossRelicChoices = new List<RelicId>();
            CardsPlayedTotal = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        public ChampionId CurrentRival
        {
            get
            {
                int idx = Math.Max(0, Math.Min(RivalOrder.Count - 1, ActNumber - 1));
                return RivalOrder.Count > 0 ? RivalOrder[idx] : ChampionId.Joao;
            }
        }

        public int CountCopies(string defId)
        {
            return Deck.Count(c => string.Equals(c.DefId, defId, StringComparison.OrdinalIgnoreCase));
        }

        public bool CanAddCardToDeck(string defId)
        {
            if (Deck.Count >= DeckPresets.CampaignMaxSize) return false;
            if (!CardCatalog.Exists(defId)) return false;
            CardDef def = CardCatalog.Get(defId);
            if (def.IsToken) return false;
            int max = def.IsSpecial ? 1 : 2;
            return CountCopies(defId) < max;
        }

        public bool CanRemoveCardFromDeck(DeckCardInstance inst)
        {
            if (inst == null || Deck.Count <= DeckPresets.CampaignMinSize) return false;
            ChampionDef heroDef = ChampionCatalog.Get(Hero);
            if (heroDef.SpecialCardIds.Any(s => string.Equals(s, inst.DefId, StringComparison.OrdinalIgnoreCase)))
                return false;
            return true;
        }

        public string MostPlayedCardSummary()
        {
            if (CardsPlayedTotal.Count == 0) return "Aucune";
            KeyValuePair<string, int> top = CardsPlayedTotal.OrderByDescending(kv => kv.Value).First();
            return CardCatalog.Get(top.Key).Name + " (" + top.Value + " fois)";
        }
    }

    public static class CampaignManager
    {
        public static CampaignRun CreateNewRun(ChampionId hero, BotDifficulty difficulty, ulong seed)
        {
            DeterministicRng rng = new DeterministicRng(seed);
            List<ChampionId> rivals = ChampionCatalog.CampaignCoreFour
                .Where(c => c != hero)
                .ToList();

            for (int i = rivals.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                ChampionId tmp = rivals[i];
                rivals[i] = rivals[j];
                rivals[j] = tmp;
            }

            CampaignRun run = new CampaignRun
            {
                RunId = Guid.NewGuid().ToString("N").Substring(0, 12),
                MasterSeed = seed,
                Rng = rng,
                Hero = hero,
                Difficulty = difficulty,
                RivalOrder = rivals,
                ActNumber = 1,
                HaltNumber = 1,
                Phase = CampaignPhase.MapChoice,
                CurrentNode = HaltNodeKind.Ordinary1,
                HeartHp = 35,
                MaxHeartHp = 35,
                Gold = 12,
                Deck = DeckPresets.BuildQuickDuel10(hero)
            };
            return run;
        }

        public static List<HaltNodeKind> GetAvailableNodesForCurrentHalt(CampaignRun run)
        {
            switch (run.HaltNumber)
            {
                case 1: return new List<HaltNodeKind> { HaltNodeKind.Ordinary1 };
                case 2: return new List<HaltNodeKind> { HaltNodeKind.Event, HaltNodeKind.Merchant };
                case 3: return new List<HaltNodeKind> { HaltNodeKind.Ordinary2, HaltNodeKind.Elite };
                case 4: return new List<HaltNodeKind> { HaltNodeKind.Bivouac };
                default: return new List<HaltNodeKind> { HaltNodeKind.Boss };
            }
        }

        public static CombatSetupConfig EnterNode(CampaignRun run, HaltNodeKind node)
        {
            run.CurrentNode = node;
            run.PathHistory.Add("A" + run.ActNumber + "-H" + run.HaltNumber + ":" + node);

            if (node == HaltNodeKind.Ordinary1 || node == HaltNodeKind.Ordinary2 ||
                node == HaltNodeKind.Elite || node == HaltNodeKind.Boss)
            {
                run.Phase = CampaignPhase.InCombat;
                return BuildEncounterConfig(run, node);
            }

            if (node == HaltNodeKind.Merchant)
            {
                run.Phase = CampaignPhase.Merchant;
                run.CurrentMerchant = GenerateMerchantOffers(run);
                return null;
            }

            if (node == HaltNodeKind.Event)
            {
                run.Phase = CampaignPhase.Event;
                run.CurrentEvent = GenerateEventState(run);
                return null;
            }

            if (node == HaltNodeKind.Bivouac)
            {
                run.Phase = CampaignPhase.Bivouac;
                return null;
            }

            return null;
        }

        public static int EncounterHeartHp(CampaignRun run, HaltNodeKind node)
        {
            int act = run.ActNumber;
            int baseHp = node == HaltNodeKind.Boss ? 20 + 4 * act :
                node == HaltNodeKind.Elite ? 16 + 3 * act : 12 + 3 * act;
            return run.Difficulty == BotDifficulty.Ecuyer ? (baseHp * 2 + 2) / 3 : baseHp;
        }

        public static CombatSetupConfig BuildEncounterConfig(CampaignRun run, HaltNodeKind node)
        {

            ChampionId rival = run.CurrentRival;
            ChampionDef rivalDef = ChampionCatalog.Get(rival);

            EncounterTier tier;
            int enemyHp = EncounterHeartHp(run, node);
            string enemyName;
            BotDifficulty aiDiff;

            if (node == HaltNodeKind.Ordinary1)
            {
                tier = EncounterTier.Ordinary1;
                enemyName = rivalDef.OrdinaryEnemyTitle1;
                aiDiff = run.Difficulty == BotDifficulty.SeigneurNoir ? BotDifficulty.Chevalier : BotDifficulty.Ecuyer;
            }
            else if (node == HaltNodeKind.Ordinary2)
            {
                tier = EncounterTier.Ordinary2;
                enemyName = rivalDef.OrdinaryEnemyTitle2;
                aiDiff = run.Difficulty == BotDifficulty.SeigneurNoir ? BotDifficulty.Chevalier : BotDifficulty.Ecuyer;
            }
            else if (node == HaltNodeKind.Elite)
            {
                tier = EncounterTier.Elite;
                enemyName = rivalDef.EliteEnemyTitle;
                aiDiff = run.Difficulty;
            }
            else
            {
                tier = EncounterTier.Boss;
                enemyName = rivalDef.Name;
                aiDiff = (run.Difficulty == BotDifficulty.SeigneurNoir || run.ActNumber == 3)
                    ? BotDifficulty.SeigneurNoir
                    : BotDifficulty.Chevalier;
            }

            List<DeckCardInstance> enemyDeck = BuildEnemyEncounterDeck(rival, tier);
            ulong combatSeed = run.Rng.NextUInt64();

            return new CombatSetupConfig
            {
                Mode = GameModeKind.Campaign,
                Difficulty = aiDiff,
                Seed = combatSeed,
                Tier = tier,
                IsFirstCampaignIntroEncounter = (run.ActNumber == 1 && run.HaltNumber == 1),
                PlayerChampion = run.Hero,
                PlayerDisplayName = ChampionCatalog.Get(run.Hero).Name + " (Vous)",
                PlayerStartHp = run.HeartHp,
                PlayerMaxHp = run.MaxHeartHp,
                PlayerDeck = run.Deck.Select(c => c.CloneCopy()).ToList(),
                PlayerRelics = new List<RelicId>(run.Relics),
                EnablePlayerTalent = true,
                BotChampion = rival,
                BotDisplayName = enemyName,
                BotStartHp = enemyHp,
                BotMaxHp = enemyHp,
                BotDeck = enemyDeck
            };
        }

        public static List<DeckCardInstance> BuildEnemyEncounterDeck(ChampionId rival, EncounterTier tier)
        {
            List<CardDef> sigs = CardCatalog.GetChampionCards(rival).ToList();
            List<DeckCardInstance> deck = new List<DeckCardInstance>();

            if (tier == EncounterTier.Boss)
            {
                foreach (CardDef c in sigs)
                    deck.Add(new DeckCardInstance(c.Id, false));
                deck.Add(new DeckCardInstance("N01", false));
                deck.Add(new DeckCardInstance("N02", false));
                return deck;
            }

            List<CardDef> rivalUnits = sigs.Where(c => !c.IsSpecial && c.PlayKind == CardPlayKind.Unit).ToList();
            CardDef firstMalus = sigs.FirstOrDefault(c => !c.IsSpecial && c.Family == CardFamily.Malus && c.Id != "A01")
                                 ?? sigs.FirstOrDefault(c => !c.IsSpecial && c.Family == CardFamily.Malus);
            CardDef firstBonus = sigs.FirstOrDefault(c => !c.IsSpecial && c.Family == CardFamily.Bonus);

            // Balanced 8-card patrol recipe (5 units + 3 tactical spells, preventing 8/8 unit-flood anomaly while showcasing rival flavor)
            int unitTake = (tier == EncounterTier.Ordinary2) ? Math.Min(4, rivalUnits.Count) : Math.Min(3, rivalUnits.Count);
            for (int i = 0; i < unitTake; i++)
                deck.Add(new DeckCardInstance(rivalUnits[i].Id, false));

            if (firstMalus != null) deck.Add(new DeckCardInstance(firstMalus.Id, false));
            if (firstBonus != null) deck.Add(new DeckCardInstance(firstBonus.Id, false));

            deck.Add(new DeckCardInstance("N01", false));
            deck.Add(new DeckCardInstance("N02", false));
            if (deck.Count < 8)
            {
                CardDef secondSpell = sigs.FirstOrDefault(c => !c.IsSpecial && c.PlayKind != CardPlayKind.Unit &&
                    c.Id != "A04" && !deck.Any(d => d.DefId == c.Id));
                deck.Add(new DeckCardInstance(secondSpell != null ? secondSpell.Id : "N01", false));
            }

            if (tier == EncounterTier.Elite)
            {
                foreach (string spId in ChampionCatalog.Get(rival).SpecialCardIds)
                    deck.Add(new DeckCardInstance(spId, false));
            }

            return deck;
        }

        public static void CompleteCombat(CampaignRun run, GameEngine finishedEngine)
        {
            if (run.Phase != CampaignPhase.InCombat || !finishedEngine.IsGameOver) return;
            run.TotalTurnsPlayed += finishedEngine.RoundNumber;
            if (finishedEngine.EndedByFissure)
                run.CombatsEndedByFissure++;

            foreach (KeyValuePair<string, int> kv in finishedEngine.PlayerCardsPlayedCount)
            {
                int prev;
                run.CardsPlayedTotal.TryGetValue(kv.Key, out prev);
                run.CardsPlayedTotal[kv.Key] = prev + kv.Value;
            }

            if (finishedEngine.Winner != CampId.Player)
            {
                run.HeartHp = 0;
                run.DefeatReason = string.IsNullOrEmpty(finishedEngine.LastKillingBlowDescription)
                    ? ("Vaincu par " + finishedEngine.Bot.DisplayName)
                    : finishedEngine.LastKillingBlowDescription;
                run.Phase = CampaignPhase.DefeatSummary;
                return;
            }

            run.HeartHp = Math.Max(1, finishedEngine.Player.HeartHp);
            run.CombatsWon++;

            bool hasPieceTrouee = run.Relics.Contains(RelicId.PieceTrouee);

            if (run.CurrentNode == HaltNodeKind.Boss)
            {
                if (run.ActNumber >= 3)
                {
                    run.Phase = CampaignPhase.EpilogueVictory;
                    return;
                }

                run.Gold += 15;
                run.HeartHp = Math.Min(run.MaxHeartHp, run.HeartHp + 5);
                run.BossRelicChoices = RollUnownedRelics(run, 2);
                if (run.BossRelicChoices.Count == 0)
                {
                    run.Gold += 8;
                    AdvanceToNextHalt(run);
                }
                else
                {
                    run.Phase = CampaignPhase.BossRelicChoice;
                }
                return;
            }

            // Ordinary or Elite victory
            if (run.CurrentNode == HaltNodeKind.Elite)
            {
                run.Gold += 13 + (hasPieceTrouee ? 3 : 0);
                List<RelicId> eliteRelic = RollUnownedRelics(run, 1);
                if (eliteRelic.Count > 0)
                    run.Relics.Add(eliteRelic[0]);
                else
                    run.Gold += 8;
            }
            else
            {
                run.Gold += 8 + (hasPieceTrouee ? 3 : 0);
            }

            run.CurrentRewards = GeneratePostCombatRewards(run);
            run.Phase = CampaignPhase.PostCombatReward;
        }

        private static List<RelicId> RollUnownedRelics(CampaignRun run, int count)
        {
            List<RelicId> pool = RelicCatalog.All
                .Select(r => r.Id)
                .Where(id => !run.Relics.Contains(id))
                .ToList();

            List<RelicId> picked = new List<RelicId>();
            while (picked.Count < count && pool.Count > 0)
            {
                int idx = run.Rng.Next(pool.Count);
                picked.Add(pool[idx]);
                pool.RemoveAt(idx);
            }
            return picked;
        }

        private static List<RewardOption> GeneratePostCombatRewards(CampaignRun run)
        {
            List<RewardOption> options = new List<RewardOption>();
            bool fallbackGoldUsed = false;

            // Option A: Hero ordinary card (or Reserved card from Johann's Canal fantôme if legal!)
            string reserved = run.ReservedCardDefId;
            run.ReservedCardDefId = null; // Consumed on reward display!

            if (!string.IsNullOrEmpty(reserved) && run.CanAddCardToDeck(reserved))
            {
                options.Add(new RewardOption { Kind = RewardOptionKind.AddCard, CardDefId = reserved });
            }
            else
            {
                List<string> heroOrds = CardCatalog.GetChampionOrdinaries(run.Hero)
                    .Select(c => c.Id)
                    .Where(run.CanAddCardToDeck)
                    .ToList();
                if (heroOrds.Count > 0)
                    options.Add(new RewardOption { Kind = RewardOptionKind.AddCard, CardDefId = heroOrds[run.Rng.Next(heroOrds.Count)] });
                else if (!fallbackGoldUsed)
                {
                    fallbackGoldUsed = true;
                    options.Add(new RewardOption { Kind = RewardOptionKind.FallbackGold4, GoldAmount = 4 });
                }
            }

            // Option B: Neutral or Current Rival ordinary card (distinct from Option A)
            List<string> poolB = CardCatalog.GetNeutrals().Select(c => c.Id)
                .Concat(CardCatalog.GetChampionOrdinaries(run.CurrentRival).Select(c => c.Id))
                .Where(id => run.CanAddCardToDeck(id) && !options.Any(o => o.CardDefId == id))
                .ToList();
            if (poolB.Count > 0)
                options.Add(new RewardOption { Kind = RewardOptionKind.AddCard, CardDefId = poolB[run.Rng.Next(poolB.Count)] });
            else if (!fallbackGoldUsed)
            {
                fallbackGoldUsed = true;
                options.Add(new RewardOption { Kind = RewardOptionKind.FallbackGold4, GoldAmount = 4 });
            }

            // Option C: Upgrade 1 randomly drawn eligible card in deck
            List<DeckCardInstance> upgradable = run.Deck.Where(c => !c.IsUpgraded).ToList();
            if (upgradable.Count > 0)
            {
                DeckCardInstance pick = upgradable[run.Rng.Next(upgradable.Count)];
                options.Add(new RewardOption
                {
                    Kind = RewardOptionKind.UpgradeSpecificCard,
                    CardDefId = pick.DefId,
                    TargetDeckInstanceUid = pick.InstanceUid
                });
            }
            else if (!fallbackGoldUsed)
            {
                fallbackGoldUsed = true;
                options.Add(new RewardOption { Kind = RewardOptionKind.FallbackGold4, GoldAmount = 4 });
            }

            return options;
        }

        public static void ApplyPostCombatRewardAndAdvance(CampaignRun run, int optionIndex)
        {
            if (run.Phase != CampaignPhase.PostCombatReward || optionIndex < -1 || optionIndex >= run.CurrentRewards.Count) return;
            if (optionIndex >= 0 && optionIndex < run.CurrentRewards.Count)
            {
                RewardOption opt = run.CurrentRewards[optionIndex];
                if (!opt.Claimed)
                {
                    opt.Claimed = true;
                    if (opt.Kind == RewardOptionKind.AddCard && run.CanAddCardToDeck(opt.CardDefId))
                    {
                        run.Deck.Add(new DeckCardInstance(opt.CardDefId, false));
                    }
                    else if (opt.Kind == RewardOptionKind.UpgradeSpecificCard)
                    {
                        DeckCardInstance target = run.Deck.FirstOrDefault(c => c.InstanceUid == opt.TargetDeckInstanceUid);
                        if (target != null) target.IsUpgraded = true;
                    }
                    else if (opt.Kind == RewardOptionKind.FallbackGold4)
                    {
                        run.Gold += opt.GoldAmount;
                    }
                }
            }
            run.CurrentRewards.Clear();
            AdvanceToNextHalt(run);
        }

        public static void PickBossRelicAndAdvance(CampaignRun run, RelicId chosen)
        {
            if (run.Phase != CampaignPhase.BossRelicChoice || !run.BossRelicChoices.Contains(chosen)) return;
            if (!run.Relics.Contains(chosen))
                run.Relics.Add(chosen);
            run.BossRelicChoices.Clear();
            AdvanceToNextHalt(run);
        }

        public static MerchantState GenerateMerchantOffers(CampaignRun run)
        {
            List<string> neutrals = CardCatalog.GetNeutrals().Select(c => c.Id).Where(run.CanAddCardToDeck).ToList();
            if (neutrals.Count == 0) neutrals = CardCatalog.GetNeutrals().Select(c => c.Id).ToList();

            List<string> rivals = CardCatalog.GetChampionOrdinaries(run.CurrentRival).Select(c => c.Id).Where(run.CanAddCardToDeck).ToList();
            if (rivals.Count == 0) rivals = CardCatalog.GetChampionOrdinaries(run.CurrentRival).Select(c => c.Id).ToList();

            return new MerchantState
            {
                NeutralCardId = neutrals[run.Rng.Next(neutrals.Count)],
                RivalCardId = rivals[run.Rng.Next(rivals.Count)]
            };
        }

        public static int GetMerchantCardPrice(CampaignRun run, int basePrice)
        {
            if (run.Relics.Contains(RelicId.TicketFroisse) &&
                run.CurrentMerchant != null && !run.CurrentMerchant.TicketDiscountUsedThisVisit)
            {
                return Math.Max(0, basePrice - 4);
            }
            return basePrice;
        }

        public static EventState GenerateEventState(CampaignRun run)
        {
            ChampionId terr = run.CurrentRival;
            EventState ev = new EventState { Territory = terr };

            List<string> rivalOrds = CardCatalog.GetChampionOrdinaries(terr).Select(c => c.Id).ToList();
            ev.OfferedRivalCardId = rivalOrds[run.Rng.Next(rivalOrds.Count)];

            List<string> legalPool = CardCatalog.GetChampionOrdinaries(run.Hero).Select(c => c.Id)
                .Concat(CardCatalog.GetNeutrals().Select(c => c.Id))
                .Concat(rivalOrds)
                .Where(run.CanAddCardToDeck)
                .Distinct()
                .ToList();

            while (ev.CanalPreviewCardIds.Count < 3 && legalPool.Count > 0)
            {
                int idx = run.Rng.Next(legalPool.Count);
                ev.CanalPreviewCardIds.Add(legalPool[idx]);
                legalPool.RemoveAt(idx);
            }
            return ev;
        }

        public static void AdvanceToNextHalt(CampaignRun run)
        {
            run.CurrentMerchant = null;
            run.CurrentEvent = null;

            if (run.HaltNumber < 5)
            {
                run.HaltNumber++;
                run.Phase = CampaignPhase.MapChoice;
            }
            else if (run.ActNumber < 3)
            {
                run.ActNumber++;
                run.HaltNumber = 1;
                run.Phase = CampaignPhase.MapChoice;
            }
            else
            {
                run.Phase = CampaignPhase.EpilogueVictory;
            }
        }
    }
}
