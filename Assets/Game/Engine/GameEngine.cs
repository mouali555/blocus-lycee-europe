using System;
using System.Collections.Generic;
using System.Linq;

namespace ArthurCoeurDePierre
{
    public sealed class DeterministicRng
    {
        public ulong State { get; set; }

        public DeterministicRng(ulong seed)
        {
            State = seed == 0 ? 0x9E3779B97F4A7C15UL : seed;
        }

        public ulong NextUInt64()
        {
            ulong x = State;
            x ^= x >> 12;
            x ^= x << 25;
            x ^= x >> 27;
            State = x;
            return x * 2685821657736338717UL;
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 1) return 0;
            return (int)(NextUInt64() % (ulong)maxExclusive);
        }

        public double NextDouble()
        {
            return (NextUInt64() >> 11) * (1.0 / (1UL << 53));
        }

        public DeterministicRng Clone()
        {
            return new DeterministicRng(State);
        }
    }

    public enum ActionKind
    {
        PlayCard,
        Attack,
        ResolveScryTop2,
        EndTurn,
        Concede
    }

    public sealed class GameAction
    {
        public ActionKind Kind { get; set; }
        public CampId Actor { get; set; }
        public int HandIndex { get; set; }
        public int SlotIndex { get; set; }           // Destination ally slot (0..4) for Unit, or AttackerSlot for Attack
        public int TargetSlot1 { get; set; }         // Primary target slot (-1 = Heart for Attack, 0..4 = Unit)
        public int TargetSlot2 { get; set; }         // Secondary target slot (0..4) for Alcool / Yohann / Guitare foudroyante
        public int ChoiceBranch { get; set; }        // Infogeek: 0 = Draw 1, 1 = Deal 1 dmg to TargetSlot1; Scry: 0 = Keep, 1 = Swap

        public GameAction()
        {
            HandIndex = -1;
            SlotIndex = -1;
            TargetSlot1 = -1;
            TargetSlot2 = -1;
            ChoiceBranch = 0;
        }

        public static GameAction MakeEndTurn(CampId camp)
        {
            return new GameAction { Kind = ActionKind.EndTurn, Actor = camp };
        }
    }

    public enum GameEventType
    {
        TurnStarted,
        CardPlayed,
        CardDrawn,
        UnitSummoned,
        UnitSacrificed,
        AuraActivated,
        EquipmentAttached,
        EgoTriggered,
        SpellCast,
        UnitSilenced,
        UnitEntraved,
        UnitDissipated,
        UnitPoisoned,
        UnitBuffed,
        EsquiveConsumed,
        AttackResolved,
        DirectDamage,
        ReflectedDamage,
        HeartHealed,
        TalentTriggered,
        RelicTriggered,
        IntentionAnnounced,
        IntentionResolved,
        FissureTriggered,
        ScryPrompted,
        GameEnded
    }

    public sealed class GameEvent
    {
        public GameEventType Type { get; set; }
        public CampId Actor { get; set; }
        public CampId TargetCamp { get; set; }
        public int SourceSlot { get; set; }
        public int TargetSlot { get; set; } // -1 = Heart
        public int Value { get; set; }
        public int BlockedValue { get; set; }
        public bool TargetDestroyed { get; set; }
        public bool DodgedByEsquive { get; set; }
        public CardDef Card { get; set; }
        public bool IsUpgradedCard { get; set; }
        public string FloatingText { get; set; }

        // ---- Ancrages de présentation (remplis par le moteur au moment de l'émission, sans effet sur les règles) ----
        public int Sequence { get; set; }          // ordre global d'émission
        public int ActionSerial { get; set; }      // identifiant de l'action validée qui a produit l'événement
        public int SourceUnitUid { get; set; }     // unité source (0 = aucune)
        public int TargetUnitUid { get; set; }     // unité cible (0 = Cœur ou aucune)
        public int TargetHpAfter { get; set; }     // PV de la cible juste après ce résultat (unité ou Cœur), -1 si inconnu
        public int TargetMaxHp { get; set; }
        public CardDef TargetUnitCard { get; set; }
        public bool TargetUnitUpgraded { get; set; }
        public bool InterceptedHeartStrike { get; set; } // frappe de terrain détournée par une Garde

        public GameEvent()
        {
            SourceSlot = -1;
            TargetSlot = -1;
            TargetHpAfter = -1;
        }
    }

    public sealed class TimedAtkMod
    {
        public int Delta { get; set; }
        public CampId ExpiresAtEndOfCampTurn { get; set; }
        public string Source { get; set; }

        public TimedAtkMod Clone()
        {
            return new TimedAtkMod
            {
                Delta = Delta,
                ExpiresAtEndOfCampTurn = ExpiresAtEndOfCampTurn,
                Source = Source
            };
        }
    }

    public sealed class UnitInstance
    {
        public int CombatUnitUid { get; set; }
        public DeckCardInstance SourceCard { get; set; }
        public CardDef DisplayDef { get; set; }
        public CampId Owner { get; set; }
        public int SlotIndex { get; set; }

        public int BaseAtk { get; set; }
        public int BaseHp { get; set; }
        public int PermBonusAtk { get; set; }
        public int PermBonusHp { get; set; }
        public int CurrentHp { get; set; }

        // Mutable active attributes for current stay on board (can be stripped by Dissipation)
        public bool HasGarde { get; set; }
        public int DamageReduction { get; set; }
        public int MaxAttacksPerTurn { get; set; }
        public bool CanBypassGarde { get; set; }
        public bool TempBypassGardeThisTurn { get; set; }
        public bool HasEsquive { get; set; }
        public bool HasTurnStartGrowth { get; set; }
        public bool HasPoisonOnHit { get; set; }
        public int EndTurnHeartHeal { get; set; }

        // Negative statuses & counters
        public int AttacksRemaining { get; set; }
        public bool Silenced { get; set; }
        public bool HasEntrave { get; set; }
        public int PoisonTurns { get; set; }
        public bool ArrivedThisTurn { get; set; }

        public DeckCardInstance Equipment { get; set; }
        public List<TimedAtkMod> TempAtkMods { get; set; }

        public UnitInstance()
        {
            TempAtkMods = new List<TimedAtkMod>();
        }

        public static UnitInstance CreateFromCard(DeckCardInstance deckCard, CampId owner, int slotIndex, int uid)
        {
            CardDef def = deckCard.Def;
            CardDef visual = !string.IsNullOrEmpty(def.SummonedTokenId)
                ? CardCatalog.Get(def.SummonedTokenId)
                : def;

            int bAtk = deckCard.BaseAtk;
            int bHp = deckCard.BaseHp;

            return new UnitInstance
            {
                CombatUnitUid = uid,
                SourceCard = deckCard,
                DisplayDef = visual,
                Owner = owner,
                SlotIndex = slotIndex,
                BaseAtk = bAtk,
                BaseHp = bHp,
                PermBonusAtk = 0,
                PermBonusHp = 0,
                CurrentHp = bHp,
                HasGarde = def.HasGarde,
                DamageReduction = def.DamageReduction,
                MaxAttacksPerTurn = Math.Max(1, def.MaxAttacksPerTurn),
                CanBypassGarde = def.CanBypassGarde,
                TempBypassGardeThisTurn = false,
                HasEsquive = def.EntersWithEsquive,
                HasTurnStartGrowth = def.HasTurnStartGrowth,
                HasPoisonOnHit = def.HasPoisonOnHit,
                EndTurnHeartHeal = def.EndTurnHeartHeal,
                AttacksRemaining = Math.Max(1, def.MaxAttacksPerTurn),
                Silenced = false,
                HasEntrave = false,
                PoisonTurns = 0,
                ArrivedThisTurn = true,
                Equipment = null,
                TempAtkMods = new List<TimedAtkMod>()
            };
        }

        public string DisplayName
        {
            get { return SourceCard != null && SourceCard.IsUpgraded ? DisplayDef.Name + " +" : DisplayDef.Name; }
        }

        public int MaxHp
        {
            get { return Math.Max(1, BaseHp + PermBonusHp); }
        }

        public int EffectiveAtk
        {
            get
            {
                int total = BaseAtk + PermBonusAtk;
                for (int i = 0; i < TempAtkMods.Count; i++)
                    total += TempAtkMods[i].Delta;
                return Math.Max(0, total);
            }
        }

        public bool EffectiveBypassGarde
        {
            get { return CanBypassGarde || TempBypassGardeThisTurn; }
        }

        public bool CanDeclareAttack
        {
            get { return CurrentHp > 0 && AttacksRemaining > 0 && !Silenced && EffectiveAtk > 0; }
        }

        public UnitInstance Clone()
        {
            UnitInstance u = new UnitInstance
            {
                CombatUnitUid = CombatUnitUid,
                SourceCard = SourceCard.CloneCopy(),
                DisplayDef = DisplayDef,
                Owner = Owner,
                SlotIndex = SlotIndex,
                BaseAtk = BaseAtk,
                BaseHp = BaseHp,
                PermBonusAtk = PermBonusAtk,
                PermBonusHp = PermBonusHp,
                CurrentHp = CurrentHp,
                HasGarde = HasGarde,
                DamageReduction = DamageReduction,
                MaxAttacksPerTurn = MaxAttacksPerTurn,
                CanBypassGarde = CanBypassGarde,
                TempBypassGardeThisTurn = TempBypassGardeThisTurn,
                HasEsquive = HasEsquive,
                HasTurnStartGrowth = HasTurnStartGrowth,
                HasPoisonOnHit = HasPoisonOnHit,
                EndTurnHeartHeal = EndTurnHeartHeal,
                AttacksRemaining = AttacksRemaining,
                Silenced = Silenced,
                HasEntrave = HasEntrave,
                PoisonTurns = PoisonTurns,
                ArrivedThisTurn = ArrivedThisTurn,
                Equipment = Equipment != null ? Equipment.CloneCopy() : null,
                TempAtkMods = TempAtkMods.Select(m => m.Clone()).ToList()
            };
            return u;
        }
    }

    public enum EncounterTier
    {
        None = 0,
        Ordinary1 = 1,
        Ordinary2 = 2,
        Elite = 3,
        Boss = 4
    }

    public sealed class TerrainIntention
    {
        public ChampionId Territory { get; set; }
        public char Code { get; set; } // '0' = Calm, 'A', 'B', 'C'
        public string Title { get; set; }
        public string Description { get; set; }
        public bool IsInterceptableByGarde { get; set; }
        public int LockedUnitUid { get; set; }      // >0 if locked to a specific unit instance
        public string LockedUnitName { get; set; }
        public int LockedSlot { get; set; }         // >=0 if locked to a terrain slot (Johann C)

        public TerrainIntention()
        {
            LockedUnitUid = -1;
            LockedSlot = -1;
        }

        public TerrainIntention Clone()
        {
            return new TerrainIntention
            {
                Territory = Territory,
                Code = Code,
                Title = Title,
                Description = Description,
                IsInterceptableByGarde = IsInterceptableByGarde,
                LockedUnitUid = LockedUnitUid,
                LockedUnitName = LockedUnitName,
                LockedSlot = LockedSlot
            };
        }
    }

    public sealed class PlayerState
    {
        public CampId Camp { get; set; }
        public ChampionId Champion { get; set; }
        public string DisplayName { get; set; }
        public int HeartHp { get; set; }
        public int MaxHeartHp { get; set; }

        public int Energy { get; set; }
        public int MaxEnergy { get; set; }
        public int TurnsStarted { get; set; }
        public int EnergySpentThisTurn { get; set; }
        public int CardsPlayedThisTurn { get; set; }

        // Deferred / next-turn penalties
        public bool CannotPlayFromHand { get; set; }
        public int FirstCardSurcharge { get; set; }
        public int PendingNextTurnSurcharge { get; set; }
        public int DeferredEnergyLossNextRecharge { get; set; }

        // Talent & Relic per-turn / per-combat flags
        public bool TalentActive { get; set; }
        public bool TalentTriggeredThisWindow { get; set; }
        public List<RelicId> Relics { get; set; }
        public bool MediatorUsedThisCombat { get; set; }
        public bool FilDeCuivreUsedThisCombat { get; set; }
        public bool BrocheUsedThisCombat { get; set; }
        public int UnitsPlayedTurn1 { get; set; }

        public List<DeckCardInstance> DrawPile { get; set; }
        public List<DeckCardInstance> DiscardPile { get; set; }
        public List<DeckCardInstance> Hand { get; set; }
        public DeckCardInstance Aura { get; set; }
        public UnitInstance[] Slots { get; set; }

        public PlayerState(CampId camp, ChampionId champ, string displayName, int maxHeartHp = 35)
        {
            Camp = camp;
            Champion = champ;
            DisplayName = displayName;
            MaxHeartHp = maxHeartHp;
            HeartHp = maxHeartHp;
            Relics = new List<RelicId>();
            DrawPile = new List<DeckCardInstance>();
            DiscardPile = new List<DeckCardInstance>();
            Hand = new List<DeckCardInstance>();
            Slots = new UnitInstance[5];
        }

        public IEnumerable<UnitInstance> AliveUnits()
        {
            for (int i = 0; i < 5; i++)
                if (Slots[i] != null && Slots[i].CurrentHp > 0)
                    yield return Slots[i];
        }

        public bool HasAnyGarde()
        {
            for (int i = 0; i < 5; i++)
                if (Slots[i] != null && Slots[i].CurrentHp > 0 && Slots[i].HasGarde)
                    return true;
            return false;
        }

        public UnitInstance FirstGardeLeftToRight()
        {
            for (int i = 0; i < 5; i++)
                if (Slots[i] != null && Slots[i].CurrentHp > 0 && Slots[i].HasGarde)
                    return Slots[i];
            return null;
        }

        public PlayerState Clone()
        {
            PlayerState p = new PlayerState(Camp, Champion, DisplayName, MaxHeartHp)
            {
                HeartHp = HeartHp,
                Energy = Energy,
                MaxEnergy = MaxEnergy,
                TurnsStarted = TurnsStarted,
                EnergySpentThisTurn = EnergySpentThisTurn,
                CardsPlayedThisTurn = CardsPlayedThisTurn,
                CannotPlayFromHand = CannotPlayFromHand,
                FirstCardSurcharge = FirstCardSurcharge,
                PendingNextTurnSurcharge = PendingNextTurnSurcharge,
                DeferredEnergyLossNextRecharge = DeferredEnergyLossNextRecharge,
                TalentActive = TalentActive,
                TalentTriggeredThisWindow = TalentTriggeredThisWindow,
                Relics = new List<RelicId>(Relics),
                MediatorUsedThisCombat = MediatorUsedThisCombat,
                FilDeCuivreUsedThisCombat = FilDeCuivreUsedThisCombat,
                BrocheUsedThisCombat = BrocheUsedThisCombat,
                UnitsPlayedTurn1 = UnitsPlayedTurn1,
                DrawPile = DrawPile.Select(c => c.CloneCopy()).ToList(),
                DiscardPile = DiscardPile.Select(c => c.CloneCopy()).ToList(),
                Hand = Hand.Select(c => c.CloneCopy()).ToList(),
                Aura = Aura != null ? Aura.CloneCopy() : null
            };
            for (int i = 0; i < 5; i++)
                p.Slots[i] = Slots[i] != null ? Slots[i].Clone() : null;
            return p;
        }
    }

    public sealed class LogEntry
    {
        public int RoundNumber { get; set; }
        public CampId Actor { get; set; }
        public string Text { get; set; }
        public bool IsHighlight { get; set; }
    }

    public sealed class CombatSetupConfig
    {
        public GameModeKind Mode { get; set; }
        public BotDifficulty Difficulty { get; set; }
        public ulong Seed { get; set; }
        public CampId? ForcedFirstPlayer { get; set; }

        public ChampionId PlayerChampion { get; set; }
        public string PlayerDisplayName { get; set; }
        public int PlayerStartHp { get; set; }
        public int PlayerMaxHp { get; set; }
        public List<DeckCardInstance> PlayerDeck { get; set; }
        public List<RelicId> PlayerRelics { get; set; }
        public bool EnablePlayerTalent { get; set; }

        public ChampionId BotChampion { get; set; }
        public string BotDisplayName { get; set; }
        public int BotStartHp { get; set; }
        public int BotMaxHp { get; set; }
        public List<DeckCardInstance> BotDeck { get; set; }

        // Campaign encounter parameters
        public EncounterTier Tier { get; set; }
        public bool IsFirstCampaignIntroEncounter { get; set; }

        public CombatSetupConfig()
        {
            Mode = GameModeKind.QuickDuel10;
            Difficulty = BotDifficulty.Chevalier;
            Seed = (ulong)DateTime.UtcNow.Ticks;
            PlayerChampion = ChampionId.Arthur;
            PlayerDisplayName = "Vous";
            PlayerStartHp = 35;
            PlayerMaxHp = 35;
            BotChampion = ChampionId.Joao;
            BotDisplayName = "Adversaire";
            BotStartHp = 35;
            BotMaxHp = 35;
            PlayerRelics = new List<RelicId>();
        }
    }

    public sealed class GameEngine
    {
        public const int StartingHandSize = 3;
        public const int StartingEnergy = 2;
        public const int MaxEnergyCap = 6;
        public const int FissureStartRound = 10;

        public DeterministicRng Rng { get; set; }
        public GameModeKind Mode { get; set; }
        public BotDifficulty Difficulty { get; set; }
        public EncounterTier Tier { get; set; }
        public bool IsFirstCampaignIntroEncounter { get; set; }

        public PlayerState Player { get; set; }
        public PlayerState Bot { get; set; }
        public CampId FirstPlayer { get; set; }
        public CampId ActiveCamp { get; set; }
        public int RoundNumber { get; set; }
        public int NextUnitUid { get; set; }

        public bool IsGameOver { get; set; }
        public CampId? Winner { get; set; }
        public bool EndedByFissure { get; set; }
        public string LastKillingBlowDescription { get; set; }

        // Spider-Noir+ scry state
        public CampId? PendingScryCamp { get; set; }

        // Campaign Terrain Intention tracking
        public TerrainIntention ActiveIntention { get; set; }
        public int IntentionStepIndex { get; set; }
        public bool BossMidLifeOverrideUsed { get; set; }

        // Statistics
        public Dictionary<string, int> PlayerCardsPlayedCount { get; set; }
        public List<LogEntry> Logs { get; set; }
        public bool SuppressEvents { get; set; }

        public event Action StateChanged;
        public event Action<GameEvent> EventRaised;

        public GameEngine(ulong? seed = null)
        {
            Rng = new DeterministicRng(seed ?? (ulong)DateTime.UtcNow.Ticks);
            Logs = new List<LogEntry>();
            PlayerCardsPlayedCount = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            NextUnitUid = 1;
        }

        public PlayerState GetState(CampId camp) { return camp == CampId.Player ? Player : Bot; }
        public PlayerState GetOpponent(CampId camp) { return camp == CampId.Player ? Bot : Player; }

        public bool IsCampaignMode { get { return Mode == GameModeKind.Campaign; } }

        public void StartMatch(CombatSetupConfig cfg)
        {
            Rng = new DeterministicRng(cfg.Seed);
            Mode = cfg.Mode;
            Difficulty = cfg.Difficulty;
            Tier = cfg.Tier;
            IsFirstCampaignIntroEncounter = cfg.IsFirstCampaignIntroEncounter;

            Logs.Clear();
            PlayerCardsPlayedCount.Clear();
            IsGameOver = false;
            Winner = null;
            EndedByFissure = false;
            LastKillingBlowDescription = "";
            PendingScryCamp = null;
            ActiveIntention = null;
            IntentionStepIndex = 0;
            BossMidLifeOverrideUsed = false;
            RoundNumber = 1;
            NextUnitUid = 1;

            Player = new PlayerState(CampId.Player, cfg.PlayerChampion, cfg.PlayerDisplayName, cfg.PlayerMaxHp)
            {
                HeartHp = Math.Min(cfg.PlayerMaxHp, Math.Max(1, cfg.PlayerStartHp)),
                TalentActive = cfg.EnablePlayerTalent,
                Relics = cfg.PlayerRelics != null ? new List<RelicId>(cfg.PlayerRelics) : new List<RelicId>()
            };

            Bot = new PlayerState(CampId.Bot, cfg.BotChampion, cfg.BotDisplayName, cfg.BotMaxHp)
            {
                HeartHp = Math.Min(cfg.BotMaxHp, Math.Max(1, cfg.BotStartHp)),
                TalentActive = false
            };

            List<DeckCardInstance> pCards = cfg.PlayerDeck != null
                ? cfg.PlayerDeck.Select(c => c.CloneCopy()).ToList()
                : DeckPresets.BuildQuickDuel10(cfg.PlayerChampion);
            List<DeckCardInstance> bCards = cfg.BotDeck != null
                ? cfg.BotDeck.Select(c => c.CloneCopy()).ToList()
                : DeckPresets.BuildQuickDuel10(cfg.BotChampion);

            Player.DrawPile.AddRange(pCards);
            Bot.DrawPile.AddRange(bCards);
            Shuffle(Player.DrawPile);
            Shuffle(Bot.DrawPile);

            // Relic: Eclat poli (+2 PV at start of combat)
            if (IsCampaignMode && Player.Relics.Contains(RelicId.EclatPoli))
            {
                int healed = HealHeart(Player, 2);
                AddLog(CampId.Player, "Relique « Éclat poli » : +" + healed + " PV au Cœur (" + Player.HeartHp + "/" + Player.MaxHeartHp + " PV).", false);
            }

            // Opening hands
            if (IsCampaignMode)
            {
                DrawCampaignFairOpeningHand(Player);
                int botOpening = (Tier == EncounterTier.Ordinary1 || Tier == EncounterTier.Ordinary2) ? 2 : StartingHandSize;
                for (int i = 0; i < botOpening; i++) DrawCardInternal(Bot, false);
                FirstPlayer = CampId.Player;
            }
            else
            {
                for (int i = 0; i < StartingHandSize; i++)
                {
                    DrawCardInternal(Player, false);
                    DrawCardInternal(Bot, false);
                }
                FirstPlayer = cfg.ForcedFirstPlayer.HasValue
                    ? cfg.ForcedFirstPlayer.Value
                    : (Rng.Next(2) == 0 ? CampId.Player : CampId.Bot);
            }

            AddLog(FirstPlayer, GetState(FirstPlayer).DisplayName + " engage le duel !", true);
            if (IsCampaignMode)
                AddLog(CampId.Bot, "Campagne : la fissure s'ouvrira à la fin de la manche 10.", false);

            BeginTurn(FirstPlayer);
        }

        private void DrawCampaignFairOpeningHand(PlayerState state)
        {
            List<int> lowUnitIndices = new List<int>();
            for (int i = 0; i < state.DrawPile.Count; i++)
            {
                DeckCardInstance c = state.DrawPile[i];
                if (c.Def.PlayKind == CardPlayKind.Unit && c.Cost <= 2)
                    lowUnitIndices.Add(i);
            }

            if (lowUnitIndices.Count > 0)
            {
                int pickIdx = lowUnitIndices[Rng.Next(lowUnitIndices.Count)];
                DeckCardInstance guaranteed = state.DrawPile[pickIdx];
                state.DrawPile.RemoveAt(pickIdx);
                state.Hand.Add(guaranteed);
                Shuffle(state.DrawPile);
                DrawCardInternal(state, false);
                DrawCardInternal(state, false);
            }
            else
            {
                for (int i = 0; i < StartingHandSize; i++)
                    DrawCardInternal(state, false);
            }
        }

        private void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        /// <summary>
        /// Creates a deep copy for AI simulation without leaking hidden information:
        /// Opponent's hand and both draw piles are shuffled with a deterministic simulation seed!
        /// </summary>
        public GameEngine CloneForSimulation(ulong simSeed, CampId viewerCamp = CampId.Bot)
        {
            GameEngine g = new GameEngine(simSeed)
            {
                Mode = Mode,
                Difficulty = Difficulty,
                Tier = Tier,
                IsFirstCampaignIntroEncounter = IsFirstCampaignIntroEncounter,
                Player = Player.Clone(),
                Bot = Bot.Clone(),
                FirstPlayer = FirstPlayer,
                ActiveCamp = ActiveCamp,
                RoundNumber = RoundNumber,
                NextUnitUid = NextUnitUid,
                IsGameOver = IsGameOver,
                Winner = Winner,
                EndedByFissure = EndedByFissure,
                PendingScryCamp = PendingScryCamp,
                ActiveIntention = ActiveIntention != null ? ActiveIntention.Clone() : null,
                IntentionStepIndex = IntentionStepIndex,
                BossMidLifeOverrideUsed = BossMidLifeOverrideUsed,
                SuppressEvents = true
            };

            // Hide unknown card order from viewerCamp simulation (must NOT know opponent's hand or DrawPile order!)
            PlayerState viewerState = g.GetState(viewerCamp);
            PlayerState oppState = g.GetOpponent(viewerCamp);

            List<DeckCardInstance> hiddenOppPool = new List<DeckCardInstance>();
            hiddenOppPool.AddRange(oppState.Hand);
            hiddenOppPool.AddRange(oppState.DrawPile);
            int oppHandCount = oppState.Hand.Count;
            g.Shuffle(hiddenOppPool);
            oppState.Hand.Clear();
            oppState.DrawPile.Clear();
            for (int i = 0; i < hiddenOppPool.Count; i++)
            {
                if (i < oppHandCount) oppState.Hand.Add(hiddenOppPool[i]);
                else oppState.DrawPile.Add(hiddenOppPool[i]);
            }
            if (g.PendingScryCamp != viewerCamp)
                g.Shuffle(viewerState.DrawPile);

            return g;
        }

        private DeckCardInstance DrawCardInternal(PlayerState state, bool emitEvent)
        {
            if (state.DrawPile.Count == 0)
            {
                if (state.DiscardPile.Count == 0)
                    return null;

                state.DrawPile.AddRange(state.DiscardPile);
                state.DiscardPile.Clear();
                Shuffle(state.DrawPile);
                AddLog(state.Camp, state.DisplayName + " mélange sa défausse (" + state.DrawPile.Count + " cartes).", false);
            }

            int last = state.DrawPile.Count - 1;
            DeckCardInstance drawn = state.DrawPile[last];
            state.DrawPile.RemoveAt(last);
            state.Hand.Add(drawn);

            if (emitEvent)
            {
                RaiseEvent(new GameEvent
                {
                    Type = GameEventType.CardDrawn,
                    Actor = state.Camp,
                    TargetCamp = state.Camp,
                    Card = drawn.Def,
                    IsUpgradedCard = drawn.IsUpgraded
                });
            }
            return drawn;
        }

        private void BeginTurn(CampId camp)
        {
            if (IsGameOver) return;

            ActiveCamp = camp;
            PlayerState state = GetState(camp);
            PlayerState opp = GetOpponent(camp);
            state.TurnsStarted++;
            state.EnergySpentThisTurn = 0;
            state.CardsPlayedThisTurn = 0;

            // Reset talent window flags
            // Arthur's Serment triggers once per ENEMY turn; Joao/Johann trigger once per OWN turn; Rami triggers once per turn
            if (camp == CampId.Bot && Player.TalentActive && Player.Champion == ChampionId.Arthur)
                Player.TalentTriggeredThisWindow = false;
            if (camp == CampId.Player && Player.TalentActive &&
                (Player.Champion == ChampionId.Joao || Player.Champion == ChampionId.Johann))
                Player.TalentTriggeredThisWindow = false;
            if (Player.TalentActive && Player.Champion == ChampionId.Rami)
                Player.TalentTriggeredThisWindow = false;

            // Transfer pending next-turn card surcharge (Campaign A01)
            state.FirstCardSurcharge = state.PendingNextTurnSurcharge;
            state.PendingNextTurnSurcharge = 0;

            // Capacity progression: 2, 3, 4, 5, 6
            state.MaxEnergy = state.TurnsStarted == 1
                ? StartingEnergy
                : Math.Min(MaxEnergyCap, state.MaxEnergy + 1);

            state.Energy = state.MaxEnergy;

            // Draw 1 card except on the very first turn of the match
            bool skipFirstDraw = (state.TurnsStarted == 1 && camp == FirstPlayer);
            string drawMsg;
            if (skipFirstDraw)
            {
                drawMsg = "première pioche sautée";
            }
            else
            {
                DeckCardInstance drawn = DrawCardInternal(state, true);
                drawMsg = drawn != null
                    ? (camp == CampId.Player ? "pioche « " + drawn.DisplayName + " »" : "pioche 1 carte")
                    : "pioche vide";
            }

            // Apply deferred energy losses (J04 Négatif sur le compte)
            if (state.DeferredEnergyLossNextRecharge > 0)
            {
                int lost = Math.Min(state.Energy, state.DeferredEnergyLossNextRecharge);
                state.Energy = Math.Max(0, state.Energy - state.DeferredEnergyLossNextRecharge);
                state.DeferredEnergyLossNextRecharge = 0;
                AddLog(camp, "Négatif sur le compte : " + state.DisplayName + " perd " + lost + " ÉN après recharge (" + state.Energy + "/" + state.MaxEnergy + " ÉN).", true);
            }

            RaiseEvent(new GameEvent
            {
                Type = GameEventType.TurnStarted,
                Actor = camp,
                TargetCamp = camp,
                Value = state.Energy
            });

            AddLog(camp, "Tour " + state.TurnsStarted + " de " + state.DisplayName + " : " + drawMsg + " (" + state.Energy + "/" + state.MaxEnergy + " ÉN).", true);

            // Restore unit quotas, consume Entrave, and trigger start-of-turn unit effects left-to-right!
            for (int i = 0; i < 5; i++)
            {
                UnitInstance u = state.Slots[i];
                if (u == null || u.CurrentHp <= 0) continue;

                u.TempBypassGardeThisTurn = false;
                u.AttacksRemaining = u.MaxAttacksPerTurn;

                if (u.HasEntrave)
                {
                    u.HasEntrave = false;
                    if (u.AttacksRemaining > 0)
                        u.AttacksRemaining--;
                    AddLog(camp, "Entrave : « " + u.DisplayName + " » perd une charge d'attaque ce tour-ci (" + u.AttacksRemaining + " restante).", false);
                }

                // J06 Edgeur de Joao: if already on board at start of turn, +1/+1 for current stay
                if (u.HasTurnStartGrowth)
                {
                    u.PermBonusAtk += 1;
                    u.PermBonusHp += 1;
                    u.CurrentHp += 1;
                    AddLog(camp, "Croissance de « " + u.DisplayName + " » : +1 ATQ / +1 PV (" + u.EffectiveAtk + "/" + u.CurrentHp + ").", false);
                    RaiseEvent(new GameEvent
                    {
                        Type = GameEventType.UnitBuffed,
                        Actor = camp,
                        TargetCamp = camp,
                        TargetSlot = i,
                        FloatingText = "+1 / +1"
                    });
                }

                u.ArrivedThisTurn = false;
            }

            if (state.CannotPlayFromHand)
                AddLog(camp, "Transformation en diable : main verrouillée pour " + state.DisplayName + " ce tour-ci !", true);
            else if (state.FirstCardSurcharge > 0)
                AddLog(camp, "Surcoût actif : la première carte jouée par " + state.DisplayName + " coûte +" + state.FirstCardSurcharge + " ÉN.", true);

            // Campaign Terrain Intentions:
            // - At start of Player's turn: announce Bot's upcoming intention publicly!
            // - At start of Bot's turn: resolve the announced intention BEFORE Bot's free actions!
            if (IsCampaignMode)
            {
                if (camp == CampId.Player)
                    AnnounceNextTerrainIntention();
                else if (camp == CampId.Bot && ActiveIntention != null)
                    ResolveActiveTerrainIntention();
            }

            RaiseStateChanged();
        }

        // ==================== CAMPAIGN TERRAIN INTENTIONS ====================

        private char GetNextIntentionSymbol()
        {
            if (IsFirstCampaignIntroEncounter && IntentionStepIndex == 0)
            {
                IntentionStepIndex++;
                return '0';
            }

            // Boss mid-life override: once per combat when Bot HP <= MaxHeartHp / 2, force 'C'
            if (Tier == EncounterTier.Boss && !BossMidLifeOverrideUsed && Bot.HeartHp <= Bot.MaxHeartHp / 2)
            {
                BossMidLifeOverrideUsed = true;
                return 'C';
            }

            int idx = IsFirstCampaignIntroEncounter ? (IntentionStepIndex - 1) : IntentionStepIndex;
            IntentionStepIndex++;

            if (Tier == EncounterTier.Elite)
            {
                char[] eliteCycle = { 'A', 'C', 'B' };
                return eliteCycle[idx % 3];
            }
            if (Tier == EncounterTier.Boss)
            {
                char[] bossCycle = { 'A', 'B', 'C' };
                return bossCycle[idx % 3];
            }
            char[] ordCycle = { 'A', 'B' };
            return ordCycle[idx % 2];
        }

        private void AnnounceNextTerrainIntention()
        {
            char sym = GetNextIntentionSymbol();
            ChampionId terr = Bot.Champion;
            TerrainIntention intent = new TerrainIntention { Territory = terr, Code = sym };

            if (sym == '0')
            {
                intent.Title = "Terrain calme";
                intent.Description = "Le terrain reste calme au premier tour.";
            }
            else if (terr == ChampionId.Arthur)
            {
                if (sym == 'A')
                {
                    intent.Title = "Rempart";
                    intent.Description = "Début du tour ennemi : rend 2 PV à sa Garde la plus blessée.";
                }
                else if (sym == 'B')
                {
                    intent.Title = "Serment";
                    intent.Description = "Début du tour ennemi : donne +2 ATQ pour ce tour à son unité la plus à gauche.";
                }
                else
                {
                    intent.Title = "Jugement";
                    intent.IsInterceptableByGarde = true;
                    intent.Description = "Frappe de terrain : inflige 3 dégâts à votre Cœur (interceptable par votre Garde la plus à gauche).";
                }
            }
            else if (terr == ChampionId.Joao)
            {
                if (sym == 'A')
                {
                    intent.Title = "Réglage";
                    intent.Description = "Début du tour ennemi : gagne +1 ÉN après sa recharge.";
                }
                else if (sym == 'B')
                {
                    intent.Title = "Balance";
                    UnitInstance left = Bot.AliveUnits().FirstOrDefault();
                    if (left != null)
                    {
                        intent.LockedUnitUid = left.CombatUnitUid;
                        intent.LockedUnitName = left.DisplayName;
                        intent.Description = "Donne +1/+1 à « " + left.DisplayName + " » (case " + (left.SlotIndex + 1) + ").";
                    }
                    else
                    {
                        intent.Description = "Balance (+1/+1) : Aucune cible.";
                    }
                }
                else
                {
                    intent.Title = "Larsen";
                    intent.Description = "Inflige 2 dégâts directs à vos unités dans les cases 2 et 4.";
                }
            }
            else if (terr == ChampionId.Rami)
            {
                if (sym == 'A')
                {
                    intent.Title = "Réserve";
                    intent.Description = "Début du tour ennemi : pioche 1 carte supplémentaire.";
                }
                else if (sym == 'B')
                {
                    intent.Title = "Feinte";
                    intent.Description = "Donne Esquive à son unité de plus faible PV sans Esquive.";
                }
                else
                {
                    intent.Title = "Coup annoncé";
                    UnitInstance topAtk = Bot.AliveUnits()
                        .OrderByDescending(u => u.EffectiveAtk)
                        .ThenBy(u => u.SlotIndex)
                        .FirstOrDefault();
                    if (topAtk != null)
                    {
                        intent.LockedUnitUid = topAtk.CombatUnitUid;
                        intent.LockedUnitName = topAtk.DisplayName;
                        intent.Description = "Donne +2 ATQ et contournement de Garde ce tour à « " + topAtk.DisplayName + " » (case " + (topAtk.SlotIndex + 1) + ").";
                    }
                    else
                    {
                        intent.Description = "Coup annoncé : Aucune cible.";
                    }
                }
            }
            else // Johann
            {
                if (sym == 'A')
                {
                    intent.Title = "Parasite";
                    UnitInstance pTop = Player.AliveUnits()
                        .OrderByDescending(u => u.EffectiveAtk)
                        .ThenBy(u => u.SlotIndex)
                        .FirstOrDefault();
                    if (pTop != null)
                    {
                        intent.LockedUnitUid = pTop.CombatUnitUid;
                        intent.LockedUnitName = pTop.DisplayName;
                        intent.Description = "Inflige 1 dégât direct à votre « " + pTop.DisplayName + " » (case " + (pTop.SlotIndex + 1) + ").";
                    }
                    else
                    {
                        intent.Description = "Parasite : Aucune cible.";
                    }
                }
                else if (sym == 'B')
                {
                    intent.Title = "Relais";
                    intent.Description = "Donne +2 PV actuels et max à son unité la plus à droite.";
                }
                else
                {
                    intent.Title = "Court-circuit";
                    UnitInstance mostWounded = Player.AliveUnits()
                        .OrderByDescending(u => u.MaxHp - u.CurrentHp)
                        .ThenBy(u => u.SlotIndex)
                        .FirstOrDefault();
                    if (mostWounded != null)
                    {
                        intent.LockedSlot = mostWounded.SlotIndex;
                        List<int> zone = new List<int>();
                        if (intent.LockedSlot > 0) zone.Add(intent.LockedSlot);
                        zone.Add(intent.LockedSlot + 1);
                        if (intent.LockedSlot < 4) zone.Add(intent.LockedSlot + 2);
                        intent.Description = "Inflige 2 dégâts directs aux occupants des cases " + string.Join(", ", zone) + ".";
                    }
                    else
                    {
                        intent.Description = "Court-circuit : Aucune cible.";
                    }
                }
            }

            ActiveIntention = intent;
            RaiseEvent(new GameEvent
            {
                Type = GameEventType.IntentionAnnounced,
                Actor = CampId.Bot,
                FloatingText = intent.Title
            });
        }

        private UnitInstance FindUnitByUid(PlayerState state, int uid)
        {
            if (uid <= 0) return null;
            for (int i = 0; i < 5; i++)
                if (state.Slots[i] != null && state.Slots[i].CurrentHp > 0 && state.Slots[i].CombatUnitUid == uid)
                    return state.Slots[i];
            return null;
        }

        private void ResolveActiveTerrainIntention()
        {
            TerrainIntention intent = ActiveIntention;
            ActiveIntention = null;
            if (intent == null || intent.Code == '0' || IsGameOver) return;

            ChampionId terr = intent.Territory;
            char sym = intent.Code;

            if (terr == ChampionId.Arthur)
            {
                if (sym == 'A')
                {
                    UnitInstance g = Bot.AliveUnits()
                        .Where(u => u.HasGarde)
                        .OrderByDescending(u => u.MaxHp - u.CurrentHp)
                        .ThenBy(u => u.SlotIndex)
                        .FirstOrDefault();
                    if (g != null)
                    {
                        int before = g.CurrentHp;
                        g.CurrentHp = Math.Min(g.MaxHp, g.CurrentHp + 2);
                        AddLog(CampId.Bot, "Intention [Rempart] : « " + g.DisplayName + " » récupère " + (g.CurrentHp - before) + " PV.", false);
                    }
                }
                else if (sym == 'B')
                {
                    UnitInstance left = Bot.AliveUnits().FirstOrDefault();
                    if (left != null)
                    {
                        left.TempAtkMods.Add(new TimedAtkMod { Delta = 2, ExpiresAtEndOfCampTurn = CampId.Bot, Source = "Serment" });
                        AddLog(CampId.Bot, "Intention [Serment] : « " + left.DisplayName + " » gagne +2 ATQ ce tour.", false);
                    }
                }
                else if (sym == 'C')
                {
                    UnitInstance guard = Player.FirstGardeLeftToRight();
                    if (guard != null)
                    {
                        if (guard.HasEsquive)
                        {
                            guard.HasEsquive = false;
                            AddLog(CampId.Player, "« " + guard.DisplayName + " » a intercepté et esquivé Jugement (3 dégâts évités) !", true);
                            CheckRamiDodgeTalent();
                        }
                        else
                        {
                            int dmg = Math.Max(0, 3 - guard.DamageReduction);
                            int lost = Math.Min(guard.CurrentHp, dmg);
                            guard.CurrentHp -= lost;
                            AddLog(CampId.Player, "« " + guard.DisplayName + " » a intercepté Jugement (" + lost + " dégâts subis) !", true);
                            RaiseEvent(new GameEvent
                            {
                                Type = GameEventType.IntentionResolved,
                                Actor = CampId.Bot,
                                TargetCamp = CampId.Player,
                                TargetSlot = guard.SlotIndex,
                                Value = lost,
                                InterceptedHeartStrike = true,
                                FloatingText = "-" + lost
                            });
                            if (guard.CurrentHp <= 0)
                                RemoveDeadUnit(Player, guard.SlotIndex);
                            else if (lost >= 1)
                                CheckArthurSermentTalent();
                        }
                    }
                    else
                    {
                        DamageHeart(Player, 3, CampId.Bot, "Jugement du Cloître");
                    }
                }
            }
            else if (terr == ChampionId.Joao)
            {
                if (sym == 'A')
                {
                    Bot.Energy += 1;
                    AddLog(CampId.Bot, "Intention [Réglage] : " + Bot.DisplayName + " gagne +1 ÉN.", false);
                }
                else if (sym == 'B')
                {
                    UnitInstance u = FindUnitByUid(Bot, intent.LockedUnitUid);
                    if (u != null)
                    {
                        u.PermBonusAtk += 1;
                        u.PermBonusHp += 1;
                        u.CurrentHp += 1;
                        AddLog(CampId.Bot, "Intention [Balance] : « " + u.DisplayName + " » gagne +1/+1.", false);
                    }
                    else if (intent.LockedUnitUid > 0)
                    {
                        AddLog(CampId.Player, "Intention [Balance] annulée : la cible n'est plus en jeu.", false);
                    }
                }
                else if (sym == 'C')
                {
                    int[] slots = { 1, 3 }; // Cases 2 & 4
                    AddLog(CampId.Bot, "Intention [Larsen] : onde sonore sur les cases 2 et 4 !", true);
                    for (int k = 0; k < slots.Length; k++)
                    {
                        int s = slots[k];
                        if (Player.Slots[s] != null)
                            ApplyDirectEffectDamageToUnit(Player, s, 2, CampId.Bot, "Larsen");
                    }
                }
            }
            else if (terr == ChampionId.Rami)
            {
                if (sym == 'A')
                {
                    DrawCardInternal(Bot, true);
                    AddLog(CampId.Bot, "Intention [Réserve] : " + Bot.DisplayName + " pioche 1 carte.", false);
                }
                else if (sym == 'B')
                {
                    UnitInstance u = Bot.AliveUnits()
                        .Where(x => !x.HasEsquive)
                        .OrderBy(x => x.CurrentHp)
                        .ThenBy(x => x.SlotIndex)
                        .FirstOrDefault();
                    if (u != null)
                    {
                        u.HasEsquive = true;
                        AddLog(CampId.Bot, "Intention [Feinte] : « " + u.DisplayName + " » gagne Esquive.", false);
                    }
                }
                else if (sym == 'C')
                {
                    UnitInstance u = FindUnitByUid(Bot, intent.LockedUnitUid);
                    if (u != null)
                    {
                        u.TempAtkMods.Add(new TimedAtkMod { Delta = 2, ExpiresAtEndOfCampTurn = CampId.Bot, Source = "Coup annoncé" });
                        u.TempBypassGardeThisTurn = true;
                        AddLog(CampId.Bot, "Intention [Coup annoncé] : « " + u.DisplayName + " » gagne +2 ATQ et contourne Garde ce tour !", true);
                    }
                    else if (intent.LockedUnitUid > 0)
                    {
                        AddLog(CampId.Player, "Intention [Coup annoncé] annulée : l'attaquant désigné a été éliminé !", true);
                    }
                }
            }
            else // Johann
            {
                if (sym == 'A')
                {
                    UnitInstance u = FindUnitByUid(Player, intent.LockedUnitUid);
                    if (u != null)
                    {
                        AddLog(CampId.Bot, "Intention [Parasite] : 1 dégât direct sur « " + u.DisplayName + " ».", false);
                        ApplyDirectEffectDamageToUnit(Player, u.SlotIndex, 1, CampId.Bot, "Parasite");
                    }
                    else if (intent.LockedUnitUid > 0)
                    {
                        AddLog(CampId.Player, "Intention [Parasite] annulée : l'unité ciblée n'est plus là.", false);
                    }
                }
                else if (sym == 'B')
                {
                    UnitInstance right = Bot.AliveUnits().LastOrDefault();
                    if (right != null)
                    {
                        right.PermBonusHp += 2;
                        right.CurrentHp += 2;
                        AddLog(CampId.Bot, "Intention [Relais] : « " + right.DisplayName + " » gagne +2 PV.", false);
                    }
                }
                else if (sym == 'C')
                {
                    if (intent.LockedSlot >= 0)
                    {
                        AddLog(CampId.Bot, "Intention [Court-circuit] : décharge autour de la case " + (intent.LockedSlot + 1) + " !", true);
                        for (int s = Math.Max(0, intent.LockedSlot - 1); s <= Math.Min(4, intent.LockedSlot + 1); s++)
                        {
                            if (Player.Slots[s] != null)
                                ApplyDirectEffectDamageToUnit(Player, s, 2, CampId.Bot, "Court-circuit");
                        }
                    }
                }
            }
        }

        // ==================== EFFECTIVE COST & ACTION VALIDATION ====================

        public int GetEffectiveCardCost(CampId camp, DeckCardInstance card)
        {
            PlayerState state = GetState(camp);
            return card.Cost + state.FirstCardSurcharge;
        }

        public bool CanPlayHandCard(CampId camp, int handIndex, out string reason)
        {
            reason = "";
            if (IsGameOver) { reason = "La partie est terminée."; return false; }
            if (PendingScryCamp.HasValue) { reason = "Terminez d'abord l'observation de Spider-Noir."; return false; }
            if (camp != ActiveCamp) { reason = "Ce n'est pas votre tour."; return false; }

            PlayerState state = GetState(camp);
            PlayerState opp = GetOpponent(camp);

            if (IsCampaignMode && Difficulty == BotDifficulty.Ecuyer && camp == CampId.Bot && state.EnergySpentThisTurn > 0)
            {
                reason = "En initiation, le rival joue une seule carte par tour.";
                return false;
            }
            if (state.CannotPlayFromHand)
            {
                reason = "Transformation en diable vous interdit de jouer des cartes de la main ce tour-ci.";
                return false;
            }
            if (handIndex < 0 || handIndex >= state.Hand.Count)
            {
                reason = "Carte introuvable en main.";
                return false;
            }

            DeckCardInstance card = state.Hand[handIndex];
            CardDef def = card.Def;
            int cost = GetEffectiveCardCost(camp, card);
            if (state.Energy < cost)
            {
                reason = "Énergie insuffisante (" + state.Energy + " / " + cost + " ÉN).";
                return false;
            }

            if (def.PlayKind == CardPlayKind.Aura && state.Aura != null)
            {
                reason = "Emplacement d'aura déjà occupé par « " + state.Aura.DisplayName + " ».";
                return false;
            }

            switch (def.Targeting)
            {
                case TargetRule.SingleEnemyUnit:
                case TargetRule.OneOrTwoDistinctEnemyUnits:
                    if (!opp.AliveUnits().Any())
                    {
                        reason = "Aucune unité ennemie en jeu.";
                        return false;
                    }
                    break;
                case TargetRule.TwoDistinctEnemyUnits:
                    if (opp.AliveUnits().Count() < 2)
                    {
                        reason = "« " + def.Name + " » nécessite au moins deux unités ennemies.";
                        return false;
                    }
                    break;
                case TargetRule.SingleAlliedUnit:
                    if (!state.AliveUnits().Any())
                    {
                        reason = "Aucune unité alliée à cibler.";
                        return false;
                    }
                    break;
                case TargetRule.SingleAlliedUnitWithoutEquipment:
                    if (!state.AliveUnits().Any(u => u.Equipment == null))
                    {
                        reason = "Aucune unité alliée libre d'équipement.";
                        return false;
                    }
                    break;
                case TargetRule.SingleAlliedUnitWithoutEsquive:
                    if (!state.AliveUnits().Any(u => !u.HasEsquive))
                    {
                        reason = "Aucune unité alliée sans Esquive disponible.";
                        return false;
                    }
                    break;
            }

            return true;
        }

        public List<int> GetValidAttackTargetSlots(CampId attackerCamp, int attackerSlot)
        {
            PlayerState atkState = GetState(attackerCamp);
            PlayerState opp = GetOpponent(attackerCamp);
            UnitInstance atk = (attackerSlot >= 0 && attackerSlot < 5) ? atkState.Slots[attackerSlot] : null;
            bool bypass = atk != null && atk.EffectiveBypassGarde;

            List<int> gardes = new List<int>();
            List<int> all = new List<int>();
            for (int i = 0; i < 5; i++)
            {
                if (opp.Slots[i] != null && opp.Slots[i].CurrentHp > 0)
                {
                    all.Add(i);
                    if (opp.Slots[i].HasGarde) gardes.Add(i);
                }
            }

            if (!bypass && gardes.Count > 0)
                return gardes;
            return all;
        }

        public bool CanAttackHeart(CampId attackerCamp, int attackerSlot, out string refusalReason)
        {
            refusalReason = "";
            PlayerState atkState = GetState(attackerCamp);
            PlayerState opp = GetOpponent(attackerCamp);
            if (attackerSlot < 0 || attackerSlot >= 5 || atkState.Slots[attackerSlot] == null)
            {
                refusalReason = "Attaquant invalide.";
                return false;
            }
            UnitInstance atk = atkState.Slots[attackerSlot];
            if (!atk.CanDeclareAttack)
            {
                refusalReason = atk.Silenced ? "Cette unité est réduite au Silence."
                    : (atk.EffectiveAtk <= 0 ? "Une unité à 0 ATQ ne peut pas attaquer." : "Plus d'attaque disponible ce tour.");
                return false;
            }

            if (!atk.EffectiveBypassGarde)
            {
                UnitInstance blocker = opp.FirstGardeLeftToRight();
                if (blocker != null)
                {
                    refusalReason = "« " + blocker.DisplayName + " » protège le Cœur (Garde).";
                    return false;
                }
            }
            return true;
        }

        public bool CanExecuteAction(GameAction act, out string reason)
        {
            reason = "";
            if (act == null) { reason = "Action nulle."; return false; }
            if (IsGameOver) { reason = "La partie est terminée."; return false; }

            if (act.Kind == ActionKind.Concede)
                return true;

            if (PendingScryCamp.HasValue)
            {
                if (act.Kind == ActionKind.ResolveScryTop2 && act.Actor == PendingScryCamp.Value)
                    return true;
                reason = "Choisissez d'abord l'ordre des 2 cartes (Spider-Noir +).";
                return false;
            }

            if (act.Actor != ActiveCamp) { reason = "Ce n'est pas le tour de ce camp."; return false; }

            PlayerState state = GetState(act.Actor);
            PlayerState opp = GetOpponent(act.Actor);

            if (act.Kind == ActionKind.EndTurn)
                return true;

            if (act.Kind == ActionKind.Attack)
            {
                if (act.SlotIndex < 0 || act.SlotIndex >= 5 || state.Slots[act.SlotIndex] == null)
                {
                    reason = "Aucun attaquant dans cette case.";
                    return false;
                }
                UnitInstance attacker = state.Slots[act.SlotIndex];
                if (!attacker.CanDeclareAttack)
                {
                    reason = attacker.Silenced ? "« " + attacker.DisplayName + " » est sous Silence."
                        : (attacker.EffectiveAtk <= 0 ? "ATQ nulle." : "Quota d'attaque épuisé.");
                    return false;
                }

                if (act.TargetSlot1 == -1)
                    return CanAttackHeart(act.Actor, act.SlotIndex, out reason);

                if (act.TargetSlot1 < 0 || act.TargetSlot1 >= 5 || opp.Slots[act.TargetSlot1] == null)
                {
                    reason = "Cible introuvable.";
                    return false;
                }
                List<int> valid = GetValidAttackTargetSlots(act.Actor, act.SlotIndex);
                if (!valid.Contains(act.TargetSlot1))
                {
                    UnitInstance blocker = opp.FirstGardeLeftToRight();
                    reason = blocker != null
                        ? "« " + blocker.DisplayName + " » protège cette unité (Garde)."
                        : "Cible non autorisée.";
                    return false;
                }
                return true;
            }

            if (act.Kind == ActionKind.PlayCard)
            {
                if (!CanPlayHandCard(act.Actor, act.HandIndex, out reason))
                    return false;

                DeckCardInstance card = state.Hand[act.HandIndex];
                CardDef def = card.Def;

                if (def.PlayKind == CardPlayKind.Unit && (act.SlotIndex < 0 || act.SlotIndex >= 5))
                {
                    reason = "Choisissez un emplacement (1 à 5).";
                    return false;
                }

                switch (def.Targeting)
                {
                    case TargetRule.SingleEnemyUnit:
                        if (act.TargetSlot1 < 0 || act.TargetSlot1 >= 5 || opp.Slots[act.TargetSlot1] == null)
                        {
                            reason = "Choisissez une unité ennemie.";
                            return false;
                        }
                        break;
                    case TargetRule.TwoDistinctEnemyUnits:
                        if (act.TargetSlot1 < 0 || act.TargetSlot1 >= 5 || opp.Slots[act.TargetSlot1] == null ||
                            act.TargetSlot2 < 0 || act.TargetSlot2 >= 5 || opp.Slots[act.TargetSlot2] == null ||
                            act.TargetSlot1 == act.TargetSlot2)
                        {
                            reason = "Choisissez deux unités ennemies distinctes.";
                            return false;
                        }
                        break;
                    case TargetRule.OneOrTwoDistinctEnemyUnits:
                    {
                        int enemyCount = opp.AliveUnits().Count();
                        if (act.TargetSlot1 < 0 || act.TargetSlot1 >= 5 || opp.Slots[act.TargetSlot1] == null)
                        {
                            reason = "Choisissez une première cible ennemie.";
                            return false;
                        }
                        if (enemyCount >= 2)
                        {
                            if (act.TargetSlot2 < 0 || act.TargetSlot2 >= 5 || opp.Slots[act.TargetSlot2] == null ||
                                act.TargetSlot1 == act.TargetSlot2)
                            {
                                reason = "Choisissez une seconde unité ennemie distincte.";
                                return false;
                            }
                        }
                        break;
                    }
                    case TargetRule.SingleAlliedUnit:
                        if (act.TargetSlot1 < 0 || act.TargetSlot1 >= 5 || state.Slots[act.TargetSlot1] == null)
                        {
                            reason = "Choisissez une unité alliée.";
                            return false;
                        }
                        break;
                    case TargetRule.SingleAlliedUnitWithoutEquipment:
                        if (act.TargetSlot1 < 0 || act.TargetSlot1 >= 5 || state.Slots[act.TargetSlot1] == null ||
                            state.Slots[act.TargetSlot1].Equipment != null)
                        {
                            reason = "Choisissez une unité alliée sans équipement.";
                            return false;
                        }
                        break;
                    case TargetRule.SingleAlliedUnitWithoutEsquive:
                        if (act.TargetSlot1 < 0 || act.TargetSlot1 >= 5 || state.Slots[act.TargetSlot1] == null ||
                            state.Slots[act.TargetSlot1].HasEsquive)
                        {
                            reason = "Choisissez une unité alliée sans Esquive.";
                            return false;
                        }
                        break;
                    case TargetRule.UnitArrivalOptionalEnemy:
                        if (opp.AliveUnits().Any())
                        {
                            if (act.TargetSlot1 < 0 || act.TargetSlot1 >= 5 || opp.Slots[act.TargetSlot1] == null)
                            {
                                reason = "Choisissez l'unité ennemie à réduire au Silence.";
                                return false;
                            }
                        }
                        break;
                    case TargetRule.UnitArrivalOptionalOtherAlly:
                    {
                        bool otherAllyExists = state.AliveUnits().Any(u => u.SlotIndex != act.SlotIndex);
                        if (otherAllyExists)
                        {
                            if (act.TargetSlot1 < 0 || act.TargetSlot1 >= 5 ||
                                act.TargetSlot1 == act.SlotIndex || state.Slots[act.TargetSlot1] == null)
                            {
                                reason = "Choisissez un autre allié pour recevoir +1 ATQ.";
                                return false;
                            }
                        }
                        break;
                    }
                    case TargetRule.UnitArrivalOptionalTwoEnemies:
                        if (opp.AliveUnits().Count() >= 2)
                        {
                            if (act.TargetSlot1 < 0 || act.TargetSlot1 >= 5 || opp.Slots[act.TargetSlot1] == null ||
                                act.TargetSlot2 < 0 || act.TargetSlot2 >= 5 || opp.Slots[act.TargetSlot2] == null ||
                                act.TargetSlot1 == act.TargetSlot2)
                            {
                                reason = "Choisissez l'ennemi attaquant (1) puis sa cible ennemie (2).";
                                return false;
                            }
                        }
                        break;
                    case TargetRule.UnitArrivalInfogeekChoice:
                        if (act.ChoiceBranch == 1)
                        {
                            if (act.TargetSlot1 < 0 || act.TargetSlot1 >= 5 || opp.Slots[act.TargetSlot1] == null)
                            {
                                reason = "Choisissez l'unité ennemie qui subira 1 dégât.";
                                return false;
                            }
                        }
                        else if (act.ChoiceBranch != 0)
                        {
                            reason = "Option d'Infogeek invalide.";
                            return false;
                        }
                        break;
                }
                return true;
            }

            reason = "Commande inconnue.";
            return false;
        }

        // ==================== ATOMIC COMMAND EXECUTION ====================

        public bool ExecuteAction(GameAction act, out string error)
        {
            if (!CanExecuteAction(act, out error))
                return false;

            ActionSerial++;
            switch (act.Kind)
            {
                case ActionKind.Concede:
                    IsGameOver = true;
                    Winner = act.Actor == CampId.Player ? CampId.Bot : CampId.Player;
                    LastKillingBlowDescription = "Abandon de " + GetState(act.Actor).DisplayName;
                    AddLog(act.Actor, GetState(act.Actor).DisplayName + " abandonne le combat.", true);
                    RaiseEvent(new GameEvent { Type = GameEventType.GameEnded, Actor = Winner.Value, TargetCamp = act.Actor });
                    RaiseStateChanged();
                    return true;

                case ActionKind.ResolveScryTop2:
                    PlayerState scryState = GetState(act.Actor);
                    PendingScryCamp = null;
                    if (act.ChoiceBranch == 1 && scryState.DrawPile.Count >= 2)
                    {
                        int n = scryState.DrawPile.Count;
                        DeckCardInstance top1 = scryState.DrawPile[n - 1];
                        scryState.DrawPile[n - 1] = scryState.DrawPile[n - 2];
                        scryState.DrawPile[n - 2] = top1;
                        AddLog(act.Actor, scryState.DisplayName + " permute les 2 cartes du dessus de sa pioche.", false);
                    }
                    else
                    {
                        AddLog(act.Actor, scryState.DisplayName + " conserve l'ordre du dessus de sa pioche.", false);
                    }
                    RaiseStateChanged();
                    return true;

                case ActionKind.PlayCard:
                    ExecutePlayCard(act);
                    RaiseStateChanged();
                    return true;

                case ActionKind.Attack:
                    ExecuteAttack(act);
                    RaiseStateChanged();
                    return true;

                case ActionKind.EndTurn:
                    ExecuteEndTurn();
                    RaiseStateChanged();
                    return true;
            }

            return false;
        }

        private void ExecutePlayCard(GameAction act)
        {
            PlayerState state = GetState(act.Actor);
            PlayerState opp = GetOpponent(act.Actor);
            DeckCardInstance card = state.Hand[act.HandIndex];
            CardDef def = card.Def;
            bool upg = card.IsUpgraded;

            int paidCost = GetEffectiveCardCost(act.Actor, card);
            state.Energy -= paidCost;
            state.EnergySpentThisTurn += paidCost;
            state.CardsPlayedThisTurn++;
            state.FirstCardSurcharge = 0; // Expires upon first payment
            state.Hand.RemoveAt(act.HandIndex);

            if (act.Actor == CampId.Player)
            {
                int prev;
                PlayerCardsPlayedCount.TryGetValue(def.Id, out prev);
                PlayerCardsPlayedCount[def.Id] = prev + 1;
            }

            RaiseEvent(new GameEvent
            {
                Type = GameEventType.CardPlayed,
                Actor = act.Actor,
                TargetCamp = act.Actor,
                TargetSlot = act.SlotIndex,
                Card = def,
                IsUpgradedCard = upg
            });

            if (def.PlayKind == CardPlayKind.Unit)
            {
                // 1. Sacrifice existing occupant if slot occupied
                if (state.Slots[act.SlotIndex] != null)
                {
                    UnitInstance victim = state.Slots[act.SlotIndex];
                    string eqInfo = victim.Equipment != null ? " (et son équipement « " + victim.Equipment.DisplayName + " »)" : "";
                    AddLog(act.Actor, state.DisplayName + " sacrifie « " + victim.DisplayName + " »" + eqInfo + " en case " + (act.SlotIndex + 1) + ".", false);
                    SendUnitToDiscard(state, act.SlotIndex, true);
                }

                // 2. Summon unit
                UnitInstance unit = UnitInstance.CreateFromCard(card, act.Actor, act.SlotIndex, NextUnitUid++);
                state.Slots[act.SlotIndex] = unit;
                if (state.TurnsStarted == 1)
                    state.UnitsPlayedTurn1++;

                AddLog(act.Actor, state.DisplayName + " pose « " + unit.DisplayName + " » en case " + (act.SlotIndex + 1) + " (" + paidCost + " ÉN).", false);
                RaiseEvent(new GameEvent
                {
                    Type = GameEventType.UnitSummoned,
                    Actor = act.Actor,
                    TargetCamp = act.Actor,
                    TargetSlot = act.SlotIndex,
                    Card = unit.DisplayDef,
                    IsUpgradedCard = upg
                });

                // Relic: Broche de ronce (first Garde played each combat gets +2/+2 HP)
                if (act.Actor == CampId.Player && IsCampaignMode && unit.HasGarde &&
                    !state.BrocheUsedThisCombat && state.Relics.Contains(RelicId.BrocheDeRonce))
                {
                    state.BrocheUsedThisCombat = true;
                    unit.PermBonusHp += 2;
                    unit.CurrentHp += 2;
                    AddLog(CampId.Player, "Relique « Broche de ronce » : « " + unit.DisplayName + " » gagne +2 PV (" + unit.CurrentHp + "/" + unit.MaxHp + ").", false);
                }

                // Relic: Médiator fendu (first unit played on turn 1 gets +1 ATQ this turn)
                if (act.Actor == CampId.Player && IsCampaignMode && state.TurnsStarted == 1 &&
                    !state.MediatorUsedThisCombat && state.Relics.Contains(RelicId.MediatorFendu))
                {
                    state.MediatorUsedThisCombat = true;
                    unit.TempAtkMods.Add(new TimedAtkMod { Delta = 1, ExpiresAtEndOfCampTurn = CampId.Player, Source = "Médiator fendu" });
                    AddLog(CampId.Player, "Relique « Médiator fendu » : « " + unit.DisplayName + " » gagne +1 ATQ ce tour.", false);
                }

                // 3. Arrival effects
                if (def.ArrivalHeartHeal > 0)
                {
                    int h = HealHeart(state, def.ArrivalHeartHeal);
                    AddLog(act.Actor, "Arrivée de « " + unit.DisplayName + " » : +" + h + " PV au Cœur (" + state.HeartHp + "/" + state.MaxHeartHp + ").", false);
                }

                if (def.Id == "A06" && act.TargetSlot1 >= 0 && opp.Slots[act.TargetSlot1] != null)
                {
                    ApplySilenceToUnit(act.Actor, opp, act.TargetSlot1, act.SlotIndex);
                }
                else if (def.Id == "R06" && act.TargetSlot1 >= 0 && state.Slots[act.TargetSlot1] != null)
                {
                    UnitInstance ally = state.Slots[act.TargetSlot1];
                    ally.PermBonusAtk += 1;
                    AddLog(act.Actor, "« " + unit.DisplayName + " » donne +1 ATQ à « " + ally.DisplayName + " » (" + ally.EffectiveAtk + " ATQ).", false);
                    RaiseEvent(new GameEvent { Type = GameEventType.UnitBuffed, Actor = act.Actor, TargetCamp = act.Actor, TargetSlot = act.TargetSlot1, FloatingText = "+1 ATQ" });
                }
                else if (def.Id == "J05")
                {
                    if (act.ChoiceBranch == 0)
                    {
                        DeckCardInstance d = DrawCardInternal(state, true);
                        AddLog(act.Actor, "« Infogeek » : " + state.DisplayName + (d != null ? " pioche 1 carte." : " tente de piocher (vide)."), false);
                    }
                    else if (act.TargetSlot1 >= 0 && opp.Slots[act.TargetSlot1] != null)
                    {
                        AddLog(act.Actor, "« Infogeek » inflige 1 dégât à « " + opp.Slots[act.TargetSlot1].DisplayName + " ».", false);
                        ApplyDirectEffectDamageToUnit(opp, act.TargetSlot1, 1, act.Actor, unit.DisplayName);
                    }
                }
                else if (def.Id == "H05" && act.TargetSlot1 >= 0 && act.TargetSlot2 >= 0 &&
                         opp.Slots[act.TargetSlot1] != null && opp.Slots[act.TargetSlot2] != null)
                {
                    ResolveOneWayForcedStrike(act.Actor, opp, act.TargetSlot1, act.TargetSlot2, unit.DisplayName);
                }

                // Joao Talent: Balance son (checked AFTER unit arrival if cumulative spend > MaxEnergy!)
                CheckJoaoBalanceSonTalent(state);
                return;
            }

            if (def.PlayKind == CardPlayKind.Aura)
            {
                state.Aura = card;
                AddLog(act.Actor, state.DisplayName + " active l'aura « " + card.DisplayName + " » près de son Cœur.", false);
                RaiseEvent(new GameEvent { Type = GameEventType.AuraActivated, Actor = act.Actor, TargetCamp = act.Actor, Card = def, FloatingText = "AURA : " + def.Name.ToUpperInvariant() });
                CheckJoaoBalanceSonTalent(state);
                return;
            }

            if (def.PlayKind == CardPlayKind.Equipment)
            {
                UnitInstance holder = state.Slots[act.TargetSlot1];
                holder.Equipment = card;
                AddLog(act.Actor, state.DisplayName + " équipe « " + holder.DisplayName + " » avec « " + card.DisplayName + " ».", false);
                RaiseEvent(new GameEvent { Type = GameEventType.EquipmentAttached, Actor = act.Actor, TargetCamp = act.Actor, TargetSlot = act.TargetSlot1, Card = def, FloatingText = "🎸 ÉQUIPÉ" });
                CheckJoaoBalanceSonTalent(state);
                return;
            }

            // Immediate Spells
            // 1. Check opponent Ego interception if spell is family MALUS
            if (def.Family == CardFamily.Malus && opp.Aura != null && opp.Aura.DefId == "A03")
            {
                DeckCardInstance ego = opp.Aura;
                opp.Aura = null;
                opp.DiscardPile.Add(ego);
                state.DiscardPile.Add(card);

                AddLog(opp.Camp, "« " + ego.DisplayName + " » de " + opp.DisplayName + " intercepte et annule « " + card.DisplayName + " » !", true);
                if (ego.IsUpgraded)
                {
                    int h = HealHeart(opp, 2);
                    AddLog(opp.Camp, "« Ego + » rend +" + h + " PV au Cœur de " + opp.DisplayName + ".", false);
                }

                RaiseEvent(new GameEvent
                {
                    Type = GameEventType.EgoTriggered,
                    Actor = opp.Camp,
                    TargetCamp = opp.Camp,
                    Card = def,
                    FloatingText = "EGO : ANNULÉ !"
                });
                CheckJoaoBalanceSonTalent(state);
                return;
            }

            // 2. Resolve Immediate Spell effect
            ResolveImmediateSpell(act, state, opp, card);
            state.DiscardPile.Add(card);
            CheckJoaoBalanceSonTalent(state);
        }

        private void ResolveImmediateSpell(GameAction act, PlayerState state, PlayerState opp, DeckCardInstance card)
        {
            CardDef def = card.Def;
            bool upg = card.IsUpgraded;

            switch (def.Id)
            {
                case "A01": // Transformation en diable
                    if (IsCampaignMode)
                    {
                        opp.PendingNextTurnSurcharge += 2;
                        AddLog(act.Actor, "« " + card.DisplayName + " » : la 1re carte de " + opp.DisplayName + " au prochain tour coûtera +2 ÉN.", true);
                        RaiseEvent(new GameEvent { Type = GameEventType.SpellCast, Actor = act.Actor, TargetCamp = opp.Camp, Card = def, FloatingText = "+2 ÉN PROCHAINE CARTE" });
                    }
                    else
                    {
                        opp.CannotPlayFromHand = true;
                        AddLog(act.Actor, "« " + card.DisplayName + " » : main de " + opp.DisplayName + " verrouillée au prochain tour !", true);
                        RaiseEvent(new GameEvent { Type = GameEventType.SpellCast, Actor = act.Actor, TargetCamp = opp.Camp, Card = def, FloatingText = "MAIN SCELLÉE !" });
                    }
                    break;

                case "A02": // Propagation de la dépression (-3 / -4 ATQ)
                {
                    int pen = upg ? -4 : -3;
                    UnitInstance t = opp.Slots[act.TargetSlot1];
                    t.TempAtkMods.Add(new TimedAtkMod { Delta = pen, ExpiresAtEndOfCampTurn = opp.Camp, Source = card.DisplayName });
                    AddLog(act.Actor, "« " + card.DisplayName + " » inflige " + pen + " ATQ à « " + t.DisplayName + " » (" + t.EffectiveAtk + " ATQ).", true);
                    RaiseEvent(new GameEvent { Type = GameEventType.SpellCast, Actor = act.Actor, TargetCamp = opp.Camp, TargetSlot = act.TargetSlot1, Value = pen, Card = def, FloatingText = pen + " ATQ" });
                    break;
                }

                case "A04": // Gothmommy (+6 PV)
                case "N04": // Calice de Cendre (+3 / +5 PV)
                {
                    int amt = def.Id == "N04" ? (upg ? 5 : 3) : 6;
                    int h = HealHeart(state, amt);
                    AddLog(act.Actor, "« " + card.DisplayName + " » : +" + h + " PV au Cœur (" + state.HeartHp + "/" + state.MaxHeartHp + ").", false);
                    break;
                }

                case "J01": // Mission locale (+2 / +3 ÉN)
                {
                    int gain = upg ? 3 : 2;
                    state.Energy += gain;
                    AddLog(act.Actor, "« " + card.DisplayName + " » : +" + gain + " ÉN disponibles ce tour (" + state.Energy + "/" + state.MaxEnergy + " ÉN).", false);
                    RaiseEvent(new GameEvent { Type = GameEventType.SpellCast, Actor = act.Actor, TargetCamp = act.Actor, Value = gain, Card = def, FloatingText = "+" + gain + " ÉN" });
                    break;
                }

                case "J03": // Alcool de Joao (mutual simultaneous strike)
                    ResolveMutualForcedStrikes(act.Actor, opp, act.TargetSlot1, act.TargetSlot2, card.DisplayName);
                    break;

                case "J04": // Négatif sur le compte (-1 / -2 ÉN next recharge)
                {
                    int loss = upg ? 2 : 1;
                    opp.DeferredEnergyLossNextRecharge += loss;
                    AddLog(act.Actor, "« " + card.DisplayName + " » : " + opp.DisplayName + " perdra " + loss + " ÉN après sa prochaine recharge.", true);
                    RaiseEvent(new GameEvent { Type = GameEventType.SpellCast, Actor = act.Actor, TargetCamp = opp.Camp, Value = -loss, Card = def, FloatingText = "-" + loss + " ÉN À VENIR" });
                    break;
                }

                case "J09": // Sèche (1 dmg simultaneously to all enemy units)
                {
                    List<int> targets = opp.AliveUnits().Select(u => u.SlotIndex).ToList();
                    AddLog(act.Actor, "« " + card.DisplayName + " » inflige 1 dégât à toutes les unités ennemies (" + targets.Count + ").", true);
                    for (int i = 0; i < targets.Count; i++)
                        ApplyDirectEffectDamageToUnit(opp, targets[i], 1, act.Actor, card.DisplayName);
                    break;
                }

                case "J10": // Prise de masse (+1/+1 to all current allied units)
                {
                    List<UnitInstance> allies = state.AliveUnits().ToList();
                    AddLog(act.Actor, "« " + card.DisplayName + " » : toutes les unités alliées présentes gagnent +1/+1 (" + allies.Count + ").", true);
                    for (int i = 0; i < allies.Count; i++)
                    {
                        UnitInstance u = allies[i];
                        u.PermBonusAtk += 1;
                        u.PermBonusHp += 1;
                        u.CurrentHp += 1;
                        RaiseEvent(new GameEvent { Type = GameEventType.UnitBuffed, Actor = act.Actor, TargetCamp = act.Actor, TargetSlot = u.SlotIndex, FloatingText = "+1 / +1" });
                    }
                    break;
                }

                case "R01": // Zaïbet le CPE (Entrave + -1 ATQ if upgraded)
                {
                    UnitInstance t = opp.Slots[act.TargetSlot1];
                    t.HasEntrave = true;
                    if (upg)
                        t.TempAtkMods.Add(new TimedAtkMod { Delta = -1, ExpiresAtEndOfCampTurn = opp.Camp, Source = card.DisplayName });
                    AddLog(act.Actor, "« " + card.DisplayName + " » applique Entrave" + (upg ? " et -1 ATQ" : "") + " à « " + t.DisplayName + " ».", true);
                    RaiseEvent(new GameEvent { Type = GameEventType.UnitEntraved, Actor = act.Actor, TargetCamp = opp.Camp, TargetSlot = act.TargetSlot1, Card = def, FloatingText = upg ? "ENTRAVE -1 ATQ" : "ENTRAVE !" });
                    break;
                }

                case "R02": // Ramadan (-2 / -3 ATQ until end of enemy's next turn)
                {
                    int pen = upg ? -3 : -2;
                    UnitInstance t = opp.Slots[act.TargetSlot1];
                    t.TempAtkMods.Add(new TimedAtkMod { Delta = pen, ExpiresAtEndOfCampTurn = opp.Camp, Source = card.DisplayName });
                    AddLog(act.Actor, "« " + card.DisplayName + " » inflige " + pen + " ATQ à « " + t.DisplayName + " » (" + t.EffectiveAtk + " ATQ).", true);
                    RaiseEvent(new GameEvent { Type = GameEventType.SpellCast, Actor = act.Actor, TargetCamp = opp.Camp, TargetSlot = act.TargetSlot1, Value = pen, Card = def, FloatingText = pen + " ATQ" });
                    break;
                }

                case "R03": // Spider-Noir (Draw 1; if upgraded and DrawPile.Count >= 2, prompt scry)
                {
                    DeckCardInstance d = DrawCardInternal(state, true);
                    AddLog(act.Actor, "« " + card.DisplayName + " » : " + state.DisplayName + (d != null ? " pioche 1 carte." : " pioche vide."), false);
                    if (upg && state.DrawPile.Count >= 2)
                    {
                        PendingScryCamp = act.Actor;
                        RaiseEvent(new GameEvent { Type = GameEventType.ScryPrompted, Actor = act.Actor });
                    }
                    break;
                }

                case "R04": // Quitter le cours de Bouckaert en scred (+2 / +3 ATQ this turn)
                {
                    int boost = upg ? 3 : 2;
                    UnitInstance t = state.Slots[act.TargetSlot1];
                    t.TempAtkMods.Add(new TimedAtkMod { Delta = boost, ExpiresAtEndOfCampTurn = state.Camp, Source = card.DisplayName });
                    AddLog(act.Actor, "« " + card.DisplayName + " » donne +" + boost + " ATQ ce tour à « " + t.DisplayName + " » (" + t.EffectiveAtk + " ATQ).", false);
                    RaiseEvent(new GameEvent { Type = GameEventType.UnitBuffed, Actor = act.Actor, TargetCamp = act.Actor, TargetSlot = act.TargetSlot1, FloatingText = "+" + boost + " ATQ" });
                    break;
                }

                case "R09": // Bangfumeur (Esquive; +2 PV heal if upgraded)
                case "H10": // Fiat Panda (Esquive; +2 PV heal if upgraded)
                {
                    UnitInstance t = state.Slots[act.TargetSlot1];
                    t.HasEsquive = true;
                    if (upg)
                        t.CurrentHp = Math.Min(t.MaxHp, t.CurrentHp + 2);
                    AddLog(act.Actor, "« " + card.DisplayName + " » confère Esquive" + (upg ? " et +2 PV" : "") + " à « " + t.DisplayName + " ».", false);
                    RaiseEvent(new GameEvent { Type = GameEventType.UnitBuffed, Actor = act.Actor, TargetCamp = act.Actor, TargetSlot = act.TargetSlot1, FloatingText = upg ? "ESQUIVE +2 PV" : "ESQUIVE" });
                    break;
                }

                case "R10": // Guitare foudroyante (2 dmg to 1 or 2 distinct enemies)
                {
                    List<int> hitSlots = new List<int> { act.TargetSlot1 };
                    if (act.TargetSlot2 >= 0 && act.TargetSlot2 != act.TargetSlot1 && opp.Slots[act.TargetSlot2] != null)
                        hitSlots.Add(act.TargetSlot2);

                    AddLog(act.Actor, "« " + card.DisplayName + " » foudroie " + hitSlots.Count + " cible(s) pour 2 dégâts !", true);
                    for (int i = 0; i < hitSlots.Count; i++)
                        ApplyDirectEffectDamageToUnit(opp, hitSlots[i], 2, act.Actor, card.DisplayName);
                    break;
                }

                case "H01": // Allez, ferme ta gueule ! (Dissipate all enemy units)
                    DissipateAllEnemyUnits(act.Actor, opp, card.DisplayName);
                    break;

                case "H02": // Dardevil Johann (Silence; +1 direct dmg if upgraded)
                {
                    ApplySilenceToUnit(act.Actor, opp, act.TargetSlot1, -1);
                    if (upg && opp.Slots[act.TargetSlot1] != null)
                        ApplyDirectEffectDamageToUnit(opp, act.TargetSlot1, 1, act.Actor, card.DisplayName);
                    break;
                }

                case "H03": // Johann Silverhand (2 dmg to target + occupied adjacent slots)
                {
                    List<int> slots = new List<int>();
                    if (act.TargetSlot1 > 0 && opp.Slots[act.TargetSlot1 - 1] != null)
                        slots.Add(act.TargetSlot1 - 1);
                    slots.Add(act.TargetSlot1);
                    if (act.TargetSlot1 < 4 && opp.Slots[act.TargetSlot1 + 1] != null)
                        slots.Add(act.TargetSlot1 + 1);

                    AddLog(act.Actor, "« " + card.DisplayName + " » frappe " + slots.Count + " case(s) pour 2 dégâts !", true);
                    for (int i = 0; i < slots.Count; i++)
                        ApplyDirectEffectDamageToUnit(opp, slots[i], 2, act.Actor, card.DisplayName);
                    break;
                }

                case "H04": // Tu n'es pas le chef (+3 / +4 PV current & max)
                {
                    int hp = upg ? 4 : 3;
                    UnitInstance t = state.Slots[act.TargetSlot1];
                    t.PermBonusHp += hp;
                    t.CurrentHp += hp;
                    AddLog(act.Actor, "« " + card.DisplayName + " » donne +" + hp + " PV à « " + t.DisplayName + " » (" + t.CurrentHp + "/" + t.MaxHp + ").", false);
                    RaiseEvent(new GameEvent { Type = GameEventType.UnitBuffed, Actor = act.Actor, TargetCamp = act.Actor, TargetSlot = act.TargetSlot1, FloatingText = "+" + hp + " PV" });
                    break;
                }

                case "H09": // Mec en sourdine (Heal 2 PV + permanent +2 ATQ)
                {
                    UnitInstance t = state.Slots[act.TargetSlot1];
                    t.CurrentHp = Math.Min(t.MaxHp, t.CurrentHp + 2);
                    t.PermBonusAtk += 2;
                    AddLog(act.Actor, "« " + card.DisplayName + " » : « " + t.DisplayName + " » récupère 2 PV et gagne +2 ATQ (" + t.EffectiveAtk + "/" + t.CurrentHp + ").", false);
                    RaiseEvent(new GameEvent { Type = GameEventType.UnitBuffed, Actor = act.Actor, TargetCamp = act.Actor, TargetSlot = act.TargetSlot1, FloatingText = "+2 ATQ / +2 PV" });
                    break;
                }
            }
        }

        // ==================== COMBAT, DISSIPATION & KEYWORD HELPERS ====================

        private void ApplySilenceToUnit(CampId caster, PlayerState targetOwner, int targetSlot, int sourceSlot)
        {
            UnitInstance victim = targetOwner.Slots[targetSlot];
            if (victim == null) return;

            bool firstTimeSilenced = !victim.Silenced;
            victim.Silenced = true;
            AddLog(caster, "« " + victim.DisplayName + " » (case " + (targetSlot + 1) + ") est réduit au Silence !", true);

            RaiseEvent(new GameEvent
            {
                Type = GameEventType.UnitSilenced,
                Actor = caster,
                TargetCamp = targetOwner.Camp,
                SourceSlot = sourceSlot,
                TargetSlot = targetSlot,
                FloatingText = "SILENCE !"
            });

            if (caster == CampId.Player && targetOwner.Camp == CampId.Bot && firstTimeSilenced)
                CheckJohannRetourSignalTalent(targetSlot);
        }

        private void DissipateAllEnemyUnits(CampId caster, PlayerState opp, string sourceName)
        {
            int firstLostGardeSlot = -1;
            List<int> dyingSlots = new List<int>();

            for (int i = 0; i < 5; i++)
            {
                UnitInstance u = opp.Slots[i];
                if (u == null || u.CurrentHp <= 0) continue;

                bool hadGarde = u.HasGarde;
                int wounds = Math.Max(0, u.MaxHp - u.CurrentHp);

                u.HasGarde = false;
                u.DamageReduction = 0;
                u.MaxAttacksPerTurn = 1;
                if (u.AttacksRemaining > 1) u.AttacksRemaining = 1;
                u.CanBypassGarde = false;
                u.TempBypassGardeThisTurn = false;
                u.HasEsquive = false;
                u.HasTurnStartGrowth = false;
                u.HasPoisonOnHit = false;
                u.EndTurnHeartHeal = 0;

                if (u.PermBonusAtk > 0) u.PermBonusAtk = 0;
                if (u.PermBonusHp > 0) u.PermBonusHp = 0;
                u.TempAtkMods.RemoveAll(m => m.Delta > 0);

                if (u.Equipment != null)
                {
                    opp.DiscardPile.Add(u.Equipment);
                    u.Equipment = null;
                }

                // Recalculate HP preserving wounds received
                u.CurrentHp = u.MaxHp - wounds;

                if (hadGarde && firstLostGardeSlot < 0)
                    firstLostGardeSlot = i;

                RaiseEvent(new GameEvent
                {
                    Type = GameEventType.UnitDissipated,
                    Actor = caster,
                    TargetCamp = opp.Camp,
                    TargetSlot = i,
                    FloatingText = "DISSIPÉ !"
                });

                if (u.CurrentHp <= 0)
                    dyingSlots.Add(i);
            }

            AddLog(caster, "« " + sourceName + " » dissipe tous les attributs positifs et équipements ennemis !", true);

            for (int i = 0; i < dyingSlots.Count; i++)
                RemoveDeadUnit(opp, dyingSlots[i]);

            if (caster == CampId.Player && firstLostGardeSlot >= 0 && opp.Slots[firstLostGardeSlot] != null)
                CheckJohannRetourSignalTalent(firstLostGardeSlot);
        }

        private void ExecuteAttack(GameAction act)
        {
            PlayerState atkState = GetState(act.Actor);
            PlayerState defState = GetOpponent(act.Actor);
            UnitInstance attacker = atkState.Slots[act.SlotIndex];

            attacker.AttacksRemaining--;

            if (act.TargetSlot1 == -1)
            {
                int dmg = attacker.EffectiveAtk;
                DamageHeart(defState, dmg, act.Actor, attacker.DisplayName, act.SlotIndex);
                return;
            }

            UnitInstance target = defState.Slots[act.TargetSlot1];

            // Esquive check
            if (target.HasEsquive)
            {
                target.HasEsquive = false;
                AddLog(act.Actor, "« " + target.DisplayName + " » esquive l'attaque de « " + attacker.DisplayName + " » !", true);
                RaiseEvent(new GameEvent
                {
                    Type = GameEventType.EsquiveConsumed,
                    Actor = act.Actor,
                    TargetCamp = defState.Camp,
                    SourceSlot = act.SlotIndex,
                    TargetSlot = act.TargetSlot1,
                    DodgedByEsquive = true,
                    FloatingText = "ESQUIVE !"
                });
                if (defState.Camp == CampId.Player && act.Actor == CampId.Bot)
                    CheckRamiDodgeTalent();
                return;
            }

            int rawAtk = attacker.EffectiveAtk;
            int blocked = Math.Min(rawAtk, target.DamageReduction);
            int dealt = Math.Max(0, rawAtk - target.DamageReduction);
            int actualHpLost = Math.Min(target.CurrentHp, dealt);
            bool targetHadGarde = target.HasGarde;
            bool targetHasGuitare = target.Equipment != null && target.Equipment.DefId == "J02";

            target.CurrentHp -= actualHpLost;
            bool targetKilled = target.CurrentHp <= 0;

            AddLog(act.Actor,
                "« " + attacker.DisplayName + " » frappe « " + target.DisplayName + " » pour " + dealt + " dégâts" +
                (blocked > 0 ? " (-" + blocked + " armure)" : "") + " -> " + Math.Max(0, target.CurrentHp) + "/" + target.MaxHp + " PV.",
                false);

            RaiseEvent(new GameEvent
            {
                Type = GameEventType.AttackResolved,
                Actor = act.Actor,
                TargetCamp = defState.Camp,
                SourceSlot = act.SlotIndex,
                TargetSlot = act.TargetSlot1,
                Value = dealt,
                BlockedValue = blocked,
                TargetDestroyed = targetKilled,
                FloatingText = dealt == 0 && blocked > 0 ? "BLOQUÉ !" : "-" + dealt
            });

            // Poison on hit (Glucide Johann)
            if (!targetKilled && actualHpLost > 0 && attacker.HasPoisonOnHit)
            {
                target.PoisonTurns = 2;
                AddLog(act.Actor, "« " + attacker.DisplayName + " » empoisonne « " + target.DisplayName + " » (2 tours) !", false);
                RaiseEvent(new GameEvent { Type = GameEventType.UnitPoisoned, Actor = act.Actor, TargetCamp = defState.Camp, TargetSlot = act.TargetSlot1, FloatingText = "☠ POISON (2)" });
            }

            // Guitare reflection (even if holder dies; never triggers a second reflection!)
            if (targetHasGuitare && actualHpLost > 0)
            {
                int reflected = actualHpLost / 2;
                if (reflected > 0 && attacker.CurrentHp > 0)
                {
                    int reflLost = Math.Min(attacker.CurrentHp, reflected);
                    attacker.CurrentHp -= reflLost;
                    AddLog(defState.Camp, "« Guitare du maître Joao » renvoie " + reflected + " dégâts à « " + attacker.DisplayName + " » !", true);
                    RaiseEvent(new GameEvent
                    {
                        Type = GameEventType.ReflectedDamage,
                        Actor = defState.Camp,
                        TargetCamp = atkState.Camp,
                        SourceSlot = act.TargetSlot1,
                        TargetSlot = act.SlotIndex,
                        Value = reflected,
                        TargetDestroyed = attacker.CurrentHp <= 0,
                        FloatingText = "-" + reflected + " RENVOI"
                    });
                }
            }

            // Process deaths
            if (targetKilled)
                RemoveDeadUnit(defState, act.TargetSlot1);
            if (attacker.CurrentHp <= 0)
                RemoveDeadUnit(atkState, act.SlotIndex);

            // Arthur Talent: Serment de pierre (once per enemy turn when allied Garde survives attack with >= 1 HP lost)
            if (!targetKilled && targetHadGarde && actualHpLost >= 1 &&
                defState.Camp == CampId.Player && act.Actor == CampId.Bot)
            {
                CheckArthurSermentTalent();
            }

            // Relic: Fil de cuivre (first attack of combat by Player that destroys a unit draws 1 card)
            if (targetKilled && act.Actor == CampId.Player && IsCampaignMode &&
                !atkState.FilDeCuivreUsedThisCombat && atkState.Relics.Contains(RelicId.FilDeCuivre))
            {
                atkState.FilDeCuivreUsedThisCombat = true;
                DrawCardInternal(atkState, true);
                AddLog(CampId.Player, "Relique « Fil de cuivre » : élimination -> vous piochez 1 carte !", true);
            }
        }

        private void ResolveMutualForcedStrikes(CampId caster, PlayerState opp, int slotA, int slotB, string sourceName)
        {
            UnitInstance a = opp.Slots[slotA];
            UnitInstance b = opp.Slots[slotB];
            if (a == null || b == null) return;

            // 1. Freeze both effective ATQs simultaneously
            int atkA = a.EffectiveAtk;
            int atkB = b.EffectiveAtk;

            // 2. Simultaneous strikes (respecting Esquive & DamageReduction)
            int lostB = 0;
            bool dodgedB = false;
            if (b.HasEsquive) { b.HasEsquive = false; dodgedB = true; }
            else { int dB = Math.Max(0, atkA - b.DamageReduction); lostB = Math.Min(b.CurrentHp, dB); }

            int lostA = 0;
            bool dodgedA = false;
            if (a.HasEsquive) { a.HasEsquive = false; dodgedA = true; }
            else { int dA = Math.Max(0, atkB - a.DamageReduction); lostA = Math.Min(a.CurrentHp, dA); }

            b.CurrentHp -= lostB;
            a.CurrentHp -= lostA;

            AddLog(caster,
                "« " + sourceName + " » : « " + a.DisplayName + " » (" + (dodgedA ? "Esquive" : "-" + lostA) + ") et « " +
                b.DisplayName + " » (" + (dodgedB ? "Esquive" : "-" + lostB) + ") s'entre-frappent !",
                true);

            RaiseEvent(new GameEvent { Type = GameEventType.AttackResolved, Actor = opp.Camp, TargetCamp = opp.Camp, SourceSlot = slotA, TargetSlot = slotB, Value = lostB, FloatingText = dodgedB ? "ESQUIVE !" : "-" + lostB });
            RaiseEvent(new GameEvent { Type = GameEventType.AttackResolved, Actor = opp.Camp, TargetCamp = opp.Camp, SourceSlot = slotB, TargetSlot = slotA, Value = lostA, FloatingText = dodgedA ? "ESQUIVE !" : "-" + lostA });

            // Poison on hit if survivor
            if (b.CurrentHp > 0 && lostB > 0 && a.HasPoisonOnHit) b.PoisonTurns = 2;
            if (a.CurrentHp > 0 && lostA > 0 && b.HasPoisonOnHit) a.PoisonTurns = 2;

            // 3. Simultaneous Guitare reflections based on actual HP lost during the strikes
            int reflToA = (b.Equipment != null && b.Equipment.DefId == "J02" && lostB > 0) ? (lostB / 2) : 0;
            int reflToB = (a.Equipment != null && a.Equipment.DefId == "J02" && lostA > 0) ? (lostA / 2) : 0;

            if (reflToA > 0)
            {
                a.CurrentHp -= Math.Min(a.CurrentHp, reflToA);
                AddLog(opp.Camp, "Renvoi de Guitare : -" + reflToA + " PV sur « " + a.DisplayName + " ».", false);
            }
            if (reflToB > 0)
            {
                b.CurrentHp -= Math.Min(b.CurrentHp, reflToB);
                AddLog(opp.Camp, "Renvoi de Guitare : -" + reflToB + " PV sur « " + b.DisplayName + " ».", false);
            }

            // 4. Process deaths
            if (a.CurrentHp <= 0) RemoveDeadUnit(opp, slotA);
            if (b.CurrentHp <= 0) RemoveDeadUnit(opp, slotB);
        }

        private void ResolveOneWayForcedStrike(CampId caster, PlayerState opp, int atkSlot, int vicSlot, string sourceName)
        {
            UnitInstance a = opp.Slots[atkSlot];
            UnitInstance b = opp.Slots[vicSlot];
            if (a == null || b == null) return;

            int atkA = a.EffectiveAtk;
            if (b.HasEsquive)
            {
                b.HasEsquive = false;
                AddLog(caster, "« " + sourceName + " » force « " + a.DisplayName + " » à frapper « " + b.DisplayName + " », qui esquive !", true);
                RaiseEvent(new GameEvent { Type = GameEventType.EsquiveConsumed, Actor = opp.Camp, TargetCamp = opp.Camp, SourceSlot = atkSlot, TargetSlot = vicSlot, FloatingText = "ESQUIVE !" });
                return;
            }

            int dealt = Math.Max(0, atkA - b.DamageReduction);
            int lostB = Math.Min(b.CurrentHp, dealt);
            bool bHasGuitare = b.Equipment != null && b.Equipment.DefId == "J02";
            b.CurrentHp -= lostB;

            AddLog(caster, "« " + sourceName + " » force « " + a.DisplayName + " » à frapper « " + b.DisplayName + " » pour " + dealt + " dégâts !", true);
            RaiseEvent(new GameEvent { Type = GameEventType.AttackResolved, Actor = opp.Camp, TargetCamp = opp.Camp, SourceSlot = atkSlot, TargetSlot = vicSlot, Value = dealt, TargetDestroyed = b.CurrentHp <= 0, FloatingText = "-" + dealt });

            if (b.CurrentHp > 0 && lostB > 0 && a.HasPoisonOnHit)
                b.PoisonTurns = 2;

            if (bHasGuitare && lostB / 2 > 0)
            {
                int refl = lostB / 2;
                a.CurrentHp -= Math.Min(a.CurrentHp, refl);
                AddLog(opp.Camp, "Renvoi de Guitare : -" + refl + " PV sur « " + a.DisplayName + " ».", false);
            }

            if (b.CurrentHp <= 0) RemoveDeadUnit(opp, vicSlot);
            if (a.CurrentHp <= 0) RemoveDeadUnit(opp, atkSlot);
        }

        private void ApplyDirectEffectDamageToUnit(PlayerState owner, int slot, int amount, CampId actor, string sourceName)
        {
            UnitInstance u = owner.Slots[slot];
            if (u == null || amount <= 0) return;

            int lost = Math.Min(u.CurrentHp, amount);
            u.CurrentHp -= lost;
            bool killed = u.CurrentHp <= 0;

            RaiseEvent(new GameEvent
            {
                Type = GameEventType.DirectDamage,
                Actor = actor,
                TargetCamp = owner.Camp,
                TargetSlot = slot,
                Value = amount,
                TargetDestroyed = killed,
                FloatingText = "-" + amount
            });

            if (killed)
                RemoveDeadUnit(owner, slot);
        }

        private void RemoveDeadUnit(PlayerState owner, int slot)
        {
            UnitInstance dead = owner.Slots[slot];
            if (dead == null) return;
            AddLog(owner.Camp, "« " + dead.DisplayName + " » (case " + (slot + 1) + ") tombe au combat.", true);
            SendUnitToDiscard(owner, slot, false);
        }

        private void SendUnitToDiscard(PlayerState owner, int slot, bool isSacrifice)
        {
            UnitInstance u = owner.Slots[slot];
            if (u == null) return;
            owner.Slots[slot] = null;

            if (u.Equipment != null)
                owner.DiscardPile.Add(u.Equipment);
            if (u.SourceCard != null)
                owner.DiscardPile.Add(u.SourceCard);

            if (isSacrifice)
            {
                RaiseEvent(new GameEvent
                {
                    Type = GameEventType.UnitSacrificed,
                    Actor = owner.Camp,
                    TargetCamp = owner.Camp,
                    TargetSlot = slot,
                    FloatingText = "SACRIFICE"
                });
            }
        }

        private int HealHeart(PlayerState state, int amount)
        {
            if (IsGameOver || amount <= 0) return 0;
            int before = state.HeartHp;
            state.HeartHp = Math.Min(state.MaxHeartHp, state.HeartHp + amount);
            int healed = state.HeartHp - before;
            if (healed > 0)
            {
                RaiseEvent(new GameEvent
                {
                    Type = GameEventType.HeartHealed,
                    Actor = state.Camp,
                    TargetCamp = state.Camp,
                    TargetSlot = -1,
                    Value = healed,
                    FloatingText = "+" + healed + " PV"
                });
            }
            return healed;
        }

        private void DamageHeart(PlayerState targetState, int dmg, CampId sourceCamp, string sourceLabel, int sourceSlot = -1)
        {
            if (IsGameOver || dmg <= 0) return;

            targetState.HeartHp = Math.Max(0, targetState.HeartHp - dmg);
            bool broken = targetState.HeartHp <= 0;

            AddLog(sourceCamp,
                "« " + sourceLabel + " » inflige " + dmg + " dégâts au Cœur de " + targetState.DisplayName +
                " (" + targetState.HeartHp + "/" + targetState.MaxHeartHp + " PV) !",
                true);

            RaiseEvent(new GameEvent
            {
                Type = GameEventType.AttackResolved,
                Actor = sourceCamp,
                TargetCamp = targetState.Camp,
                SourceSlot = sourceSlot,
                TargetSlot = -1,
                Value = dmg,
                TargetDestroyed = broken,
                FloatingText = "-" + dmg
            });

            if (broken)
            {
                IsGameOver = true;
                Winner = sourceCamp;
                LastKillingBlowDescription = sourceLabel + " (" + dmg + " dégâts)";
                AddLog(sourceCamp, "VICTOIRE DE " + GetState(sourceCamp).DisplayName.ToUpperInvariant() + " ! Le Cœur adverse est brisé !", true);
                RaiseEvent(new GameEvent { Type = GameEventType.GameEnded, Actor = sourceCamp, TargetCamp = targetState.Camp });
            }
        }

        // ==================== CAMPAIGN TALENTS ====================

        private void CheckArthurSermentTalent()
        {
            if (!IsCampaignMode || !Player.TalentActive || Player.Champion != ChampionId.Arthur) return;
            if (Player.TalentTriggeredThisWindow || IsGameOver) return;

            Player.TalentTriggeredThisWindow = true;
            int h = HealHeart(Player, 1);
            AddLog(CampId.Player, "Talent [Serment de pierre] : votre Garde a tenu bon -> +" + h + " PV au Cœur !", true);
            RaiseEvent(new GameEvent { Type = GameEventType.TalentTriggered, Actor = CampId.Player, FloatingText = "SERMENT +1 PV" });
        }

        private void CheckJoaoBalanceSonTalent(PlayerState state)
        {
            if (!IsCampaignMode || state.Camp != CampId.Player || !state.TalentActive || state.Champion != ChampionId.Joao) return;
            if (state.TalentTriggeredThisWindow || IsGameOver) return;

            if (state.EnergySpentThisTurn > state.MaxEnergy)
            {
                state.TalentTriggeredThisWindow = true;
                UnitInstance leftmost = state.AliveUnits().FirstOrDefault();
                if (leftmost != null)
                {
                    leftmost.TempAtkMods.Add(new TimedAtkMod { Delta = 1, ExpiresAtEndOfCampTurn = CampId.Player, Source = "Balance son" });
                    AddLog(CampId.Player, "Talent [Balance son] : « " + leftmost.DisplayName + " » gagne +1 ATQ ce tour !", true);
                    RaiseEvent(new GameEvent { Type = GameEventType.TalentTriggered, Actor = CampId.Player, TargetCamp = CampId.Player, TargetSlot = leftmost.SlotIndex, FloatingText = "BALANCE +1 ATQ" });
                }
                else
                {
                    AddLog(CampId.Player, "Talent [Balance son] consommé (aucune unité alliée présente).", false);
                }
            }
        }

        private void CheckRamiDodgeTalent()
        {
            if (!IsCampaignMode || !Player.TalentActive || Player.Champion != ChampionId.Rami) return;
            if (Player.TalentTriggeredThisWindow || IsGameOver) return;

            Player.TalentTriggeredThisWindow = true;
            DrawCardInternal(Player, true);
            AddLog(CampId.Player, "Talent [Un coup d'avance] : attaque esquivée -> vous piochez 1 carte !", true);
            RaiseEvent(new GameEvent { Type = GameEventType.TalentTriggered, Actor = CampId.Player, FloatingText = "COUP D'AVANCE (+1 CARTE)" });
        }

        private void CheckJohannRetourSignalTalent(int botSlot)
        {
            if (!IsCampaignMode || !Player.TalentActive || Player.Champion != ChampionId.Johann) return;
            if (ActiveCamp != CampId.Player || Player.TalentTriggeredThisWindow || IsGameOver) return;
            if (botSlot < 0 || Bot.Slots[botSlot] == null) return;

            Player.TalentTriggeredThisWindow = true;
            AddLog(CampId.Player, "Talent [Retour de signal] : 1 dégât direct sur « " + Bot.Slots[botSlot].DisplayName + " » !", true);
            ApplyDirectEffectDamageToUnit(Bot, botSlot, 1, CampId.Player, "Retour de signal");
        }

        // ==================== END OF TURN & FISSURE ====================

        private void ExecuteEndTurn()
        {
            if (IsGameOver) return;

            CampId endingCamp = ActiveCamp;
            PlayerState current = GetState(endingCamp);

            // 1. End-of-turn heals FIRST (precedes poison!)
            for (int i = 0; i < 5; i++)
            {
                UnitInstance u = current.Slots[i];
                if (u != null && u.CurrentHp > 0 && u.EndTurnHeartHeal > 0)
                {
                    int h = HealHeart(current, u.EndTurnHeartHeal);
                    AddLog(endingCamp, "« " + u.DisplayName + " » soigne le Cœur de " + current.DisplayName + " de +" + h + " PV.", false);
                }
            }

            // 2. Poison damage due on ending camp's units
            for (int i = 0; i < 5; i++)
            {
                UnitInstance u = current.Slots[i];
                if (u != null && u.CurrentHp > 0 && u.PoisonTurns > 0)
                {
                    u.PoisonTurns--;
                    AddLog(endingCamp, "Poison sur « " + u.DisplayName + " » : -1 PV (" + u.PoisonTurns + " tour(s) restant(s)).", false);
                    ApplyDirectEffectDamageToUnit(current, i, 1, GetOpponent(endingCamp).Camp, "Poison");
                }
            }

            // 3. Expire effects bound to ending camp's turn
            current.CannotPlayFromHand = false;
            current.FirstCardSurcharge = 0;

            for (int i = 0; i < 5; i++)
            {
                if (current.Slots[i] != null)
                {
                    current.Slots[i].Silenced = false;
                    current.Slots[i].TempBypassGardeThisTurn = false;
                    current.Slots[i].TempAtkMods.RemoveAll(m => m.ExpiresAtEndOfCampTurn == endingCamp);
                }
                PlayerState opp = GetOpponent(endingCamp);
                if (opp.Slots[i] != null)
                {
                    opp.Slots[i].TempAtkMods.RemoveAll(m => m.ExpiresAtEndOfCampTurn == endingCamp);
                }
            }

            // 4. Lose unused energy
            current.Energy = 0;

            // 5. Check Round completion & Campaign Fissure (after enemy's turn of Round >= 10)
            CampId nextCamp = endingCamp == CampId.Player ? CampId.Bot : CampId.Player;
            bool roundCompleted = (nextCamp == FirstPlayer);

            if (roundCompleted && IsCampaignMode && RoundNumber >= FissureStartRound)
            {
                int fissureLoss = RoundNumber - FissureStartRound + 1;
                Player.HeartHp = Math.Max(0, Player.HeartHp - fissureLoss);
                Bot.HeartHp = Math.Max(0, Bot.HeartHp - fissureLoss);

                AddLog(CampId.Bot,
                    "LA FISSURE S'ÉLARGIT (Manche " + RoundNumber + ") : les deux Cœurs perdent " + fissureLoss + " PV !",
                    true);

                RaiseEvent(new GameEvent
                {
                    Type = GameEventType.FissureTriggered,
                    Value = fissureLoss,
                    FloatingText = "FISSURE -" + fissureLoss + " PV"
                });

                // If both drop to 0 simultaneously, Player loses the campaign!
                if (Player.HeartHp <= 0)
                {
                    IsGameOver = true;
                    Winner = CampId.Bot;
                    EndedByFissure = true;
                    LastKillingBlowDescription = "La Fissure du puits de lune (-" + fissureLoss + " PV)";
                    AddLog(CampId.Bot, "DÉFAITE : votre Cœur a cédé à la Fissure du puits de lune !", true);
                    RaiseEvent(new GameEvent { Type = GameEventType.GameEnded, Actor = CampId.Bot, TargetCamp = CampId.Player });
                    return;
                }
                if (Bot.HeartHp <= 0)
                {
                    IsGameOver = true;
                    Winner = CampId.Player;
                    EndedByFissure = true;
                    LastKillingBlowDescription = "La Fissure du puits de lune (-" + fissureLoss + " PV)";
                    AddLog(CampId.Player, "VICTOIRE : le Cœur ennemi s'effondre dans la Fissure !", true);
                    RaiseEvent(new GameEvent { Type = GameEventType.GameEnded, Actor = CampId.Player, TargetCamp = CampId.Bot });
                    return;
                }
            }

            if (roundCompleted)
                RoundNumber++;

            BeginTurn(nextCamp);
        }

        private void AddLog(CampId actor, string text, bool isHighlight)
        {
            if (SuppressEvents) return;
            Logs.Add(new LogEntry
            {
                RoundNumber = RoundNumber,
                Actor = actor,
                Text = text,
                IsHighlight = isHighlight
            });
        }

        public int ActionSerial { get; private set; }
        private int _eventSequence;

        private void RaiseEvent(GameEvent ev)
        {
            if (SuppressEvents) return;
            // Ancrages lus dans l'état courant : aucune écriture sur l'état de jeu.
            ev.Sequence = ++_eventSequence;
            ev.ActionSerial = ActionSerial;
            if (Player != null && Bot != null)
            {
                PlayerState tgt = GetState(ev.TargetCamp);
                if (ev.TargetSlot >= 0 && ev.TargetSlot < 5)
                {
                    UnitInstance tu = tgt.Slots[ev.TargetSlot];
                    if (tu != null)
                    {
                        ev.TargetUnitUid = tu.CombatUnitUid;
                        ev.TargetHpAfter = Math.Max(0, tu.CurrentHp);
                        ev.TargetMaxHp = tu.MaxHp;
                        ev.TargetUnitCard = tu.SourceCard != null ? tu.SourceCard.Def : tu.DisplayDef;
                        ev.TargetUnitUpgraded = tu.SourceCard != null && tu.SourceCard.IsUpgraded;
                    }
                }
                else if (ev.TargetSlot == -1)
                {
                    ev.TargetHpAfter = tgt.HeartHp;
                    ev.TargetMaxHp = tgt.MaxHeartHp;
                }
                if (ev.SourceSlot >= 0 && ev.SourceSlot < 5)
                {
                    UnitInstance su = GetState(ev.Actor).Slots[ev.SourceSlot];
                    if (su != null) ev.SourceUnitUid = su.CombatUnitUid;
                }
            }
            Action<GameEvent> h = EventRaised;
            if (h != null) h(ev);
        }

        private void RaiseStateChanged()
        {
            if (SuppressEvents) return;
            Action h = StateChanged;
            if (h != null) h();
        }
    }
}

