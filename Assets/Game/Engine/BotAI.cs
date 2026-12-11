using System;
using System.Collections.Generic;
using System.Linq;

namespace ArthurCoeurDePierre
{
    public sealed class BotStepInfo
    {
        public GameAction Action { get; set; }
        public string Summary { get; set; }
    }

    public static class BotAI
    {
        public static GameAction ChooseNextAction(GameEngine engine, CampId actor = CampId.Bot)
        {
            if (engine.IsGameOver || engine.ActiveCamp != actor)
                return null;

            PlayerState actorState = engine.GetState(actor);

            // Handle Spider-Noir+ top-2 scry immediately
            if (engine.PendingScryCamp == actor)
            {
                int n = actorState.DrawPile.Count;
                int branch = 0;
                if (n >= 2)
                {
                    DeckCardInstance top = actorState.DrawPile[n - 1];
                    DeckCardInstance second = actorState.DrawPile[n - 2];
                    int nextCap = Math.Min(6, actorState.MaxEnergy + 1);
                    bool topPlayableNext = top.Cost <= nextCap;
                    bool secPlayableNext = second.Cost <= nextCap;
                    if (!topPlayableNext && secPlayableNext) branch = 1;
                    else if (secPlayableNext && second.Cost > top.Cost) branch = 1;
                }
                return new GameAction { Kind = ActionKind.ResolveScryTop2, Actor = actor, ChoiceBranch = branch };
            }

            List<GameAction> candidates = EnumerateCandidateActions(engine, actor);
            if (candidates.Count == 0)
                return GameAction.MakeEndTurn(actor);

            ulong baseSeed = engine.Rng.State ^ (ulong)engine.RoundNumber * 0x9E3779B97F4A7C15UL;
            GameEngine baseSim = engine.CloneForSimulation(baseSeed, actor);
            double baselineScore = EvaluateState(baseSim, actor, false);

            BotDifficulty diff = actor == CampId.Player ? BotDifficulty.SeigneurNoir : engine.Difficulty;
            DeterministicRng jitterRng = new DeterministicRng(baseSeed ^ 0x55AA55AAUL);

            List<ScoredAction> scored = new List<ScoredAction>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++)
            {
                GameAction cand = candidates[i];
                if (ShouldHoldUselessCard(engine, cand))
                    continue;

                GameEngine sim = baseSim.CloneForSimulation(baseSeed + (ulong)(i + 1) * 17UL, actor);
                string err;
                if (!sim.ExecuteAction(cand, out err))
                    continue;

                if (sim.PendingScryCamp == actor)
                    sim.ExecuteAction(new GameAction { Kind = ActionKind.ResolveScryTop2, Actor = actor, ChoiceBranch = 0 }, out err);

                // Immediate win shortcut!
                if (sim.IsGameOver && sim.Winner == actor)
                    return cand;

                double s = EvaluateState(sim, actor, true);
                if (diff == BotDifficulty.Ecuyer)
                    s += (jitterRng.NextDouble() * 10.0 - 5.0);

                scored.Add(new ScoredAction { Action = cand, Sim = sim, Score = s });
            }

            if (scored.Count == 0)
                return GameAction.MakeEndTurn(actor);

            scored.Sort((a, b) => b.Score.CompareTo(a.Score));

            // 2-ply lookahead on top K candidates for Chevalier & SeigneurNoir
            int topK = diff == BotDifficulty.SeigneurNoir ? Math.Min(7, scored.Count)
                     : (diff == BotDifficulty.Chevalier ? Math.Min(4, scored.Count) : 0);

            for (int i = 0; i < topK; i++)
            {
                GameEngine s1 = scored[i].Sim;
                if (s1.IsGameOver) continue;

                List<GameAction> nextActs = EnumerateCandidateActions(s1, actor);
                double bestFollow = EvaluateState(s1, actor, false);

                int limit = Math.Min(10, nextActs.Count);
                for (int j = 0; j < limit; j++)
                {
                    if (ShouldHoldUselessCard(s1, nextActs[j])) continue;
                    GameEngine s2 = s1.CloneForSimulation(baseSeed + (ulong)(100 + i * 16 + j), actor);
                    string err2;
                    if (!s2.ExecuteAction(nextActs[j], out err2)) continue;
                    if (s2.IsGameOver && s2.Winner == actor)
                    {
                        return scored[i].Action; // 2-step guaranteed lethal!
                    }
                    double fScore = EvaluateState(s2, actor, false);
                    if (fScore > bestFollow) bestFollow = fScore;
                }
                scored[i].Score = scored[i].Score * 0.35 + bestFollow * 0.65;
            }

            scored.Sort((a, b) => b.Score.CompareTo(a.Score));
            ScoredAction winner = scored[0];

            // Compare best action against simply ending turn (holding cards if action actually worsens our position)
            if (winner.Score < baselineScore - 1.5)
                return GameAction.MakeEndTurn(actor);

            return winner.Action;
        }

        public static BotStepInfo ExecuteNextStep(GameEngine engine)
        {
            GameAction act = ChooseNextAction(engine);
            if (act == null) return null;

            string summary = DescribeAction(engine, act);
            string err;
            if (!engine.ExecuteAction(act, out err))
            {
                GameAction end = GameAction.MakeEndTurn(CampId.Bot);
                engine.ExecuteAction(end, out err);
                return new BotStepInfo { Action = end, Summary = engine.Bot.DisplayName + " termine son tour." };
            }

            return new BotStepInfo { Action = act, Summary = summary };
        }

        private sealed class ScoredAction
        {
            public GameAction Action;
            public GameEngine Sim;
            public double Score;
        }

        private static bool ShouldHoldUselessCard(GameEngine g, GameAction act)
        {
            if (act.Kind != ActionKind.PlayCard) return false;
            PlayerState me = g.GetState(act.Actor);
            PlayerState opp = g.GetOpponent(act.Actor);
            if (act.HandIndex < 0 || act.HandIndex >= me.Hand.Count) return true;

            DeckCardInstance card = me.Hand[act.HandIndex];
            string id = card.DefId;

            // Never waste pure Heart heal at full HP
            if ((id == "A04" || id == "N04") && me.HeartHp >= me.MaxHeartHp)
                return true;

            // Never cast Sèche when enemy has 0 units
            if (id == "J09" && !opp.AliveUnits().Any())
                return true;

            // Never cast Prise de masse when we have 0 units
            if (id == "J10" && !me.AliveUnits().Any())
                return true;

            // Never cast Allez, ferme ta gueule ! unless at least one enemy has a positive attribute/buff/equipment
            if (id == "H01")
            {
                bool anyPositive = opp.AliveUnits().Any(u =>
                    u.HasGarde || u.HasEsquive || u.DamageReduction > 0 || u.MaxAttacksPerTurn > 1 ||
                    u.PermBonusAtk > 0 || u.PermBonusHp > 0 || u.Equipment != null ||
                    u.HasTurnStartGrowth || u.HasPoisonOnHit || u.EndTurnHeartHeal > 0 || u.CanBypassGarde);
                if (!anyPositive) return true;
            }

            // Never play Mission locale if current energy already pays for all other playable cards (unless triggering Joao's Campaign Talent on an active unit)
            if (id == "J01")
            {
                int costJ01 = g.GetEffectiveCardCost(act.Actor, card);
                int gain = card.IsUpgraded ? 3 : 2;
                int energyAfter = me.Energy - costJ01 + gain;
                bool hasFollowup = false;
                int otherCardsTotalCost = 0;
                for (int i = 0; i < me.Hand.Count; i++)
                {
                    if (i == act.HandIndex) continue;
                    otherCardsTotalCost += me.Hand[i].Cost;
                    if (me.Hand[i].Cost <= energyAfter) hasFollowup = true;
                }
                if (!hasFollowup) return true;

                bool triggersJoaoTalent = g.IsCampaignMode && act.Actor == CampId.Player &&
                                          me.TalentActive && me.Champion == ChampionId.Joao &&
                                          !me.TalentTriggeredThisWindow &&
                                          (me.AliveUnits().Any() || me.Hand.Any(c => c.Def.PlayKind == CardPlayKind.Unit && c.Cost <= energyAfter));
                if (otherCardsTotalCost <= me.Energy && !triggersJoaoTalent)
                    return true;
            }

            // Never waste Alcool de Joao (3 ÉN) on two low-ATQ defenders when neither dies and total damage < 6
            if (id == "J03" && act.TargetSlot1 >= 0 && act.TargetSlot2 >= 0)
            {
                UnitInstance t1 = opp.Slots[act.TargetSlot1];
                UnitInstance t2 = opp.Slots[act.TargetSlot2];
                if (t1 != null && t2 != null)
                {
                    int dOn2 = t2.HasEsquive ? 0 : Math.Max(0, t1.EffectiveAtk - t2.DamageReduction);
                    int dOn1 = t1.HasEsquive ? 0 : Math.Max(0, t2.EffectiveAtk - t1.DamageReduction);
                    bool killsEither = (dOn2 >= t2.CurrentHp) || (dOn1 >= t1.CurrentHp);
                    if (!killsEither && (dOn1 + dOn2) < 6)
                        return true;
                }
            }

            // Joao signature discipline: don't drop 2-PV Edgeur unprotected INTO an active enemy >=2 ATQ board when a 3-cost Garde is ready next turn!
            if (id == "J06" && me.TurnsStarted == 1 && me.MaxEnergy == 2 && !me.HasAnyGarde())
            {
                bool enemyAlreadyThreatens2 = opp.AliveUnits().Any(u => !u.Silenced && u.EffectiveAtk >= 2);
                bool hasThreeCostGardeInHand = me.Hand.Any(c => c.DefId == "J07" || c.DefId == "J08");
                if (enemyAlreadyThreatens2 && hasThreeCostGardeInHand)
                    return true;
            }

            // Don't buff an allied unit's ATQ for this turn ONLY (R04) if that unit cannot attack this turn!
            if (id == "R04" && act.TargetSlot1 >= 0 && me.Slots[act.TargetSlot1] != null)
            {
                UnitInstance target = me.Slots[act.TargetSlot1];
                if (target.Silenced || target.AttacksRemaining <= 0)
                    return true;
            }

            return false;
        }

        private static double EvaluateState(GameEngine g, CampId perspective, bool includeMidTurnPotential)
        {
            if (g.IsGameOver)
                return g.Winner == perspective ? 50000.0 : -50000.0;

            PlayerState me = g.GetState(perspective);
            PlayerState opp = g.GetOpponent(perspective);

            double score = 0;

            // Heart HP & Board Control value:
            // In Campaign, Player's Heart persists across 9 encounters, so clearing high-ATQ enemy threats (oppUnitMult = 1.85) prevents massive attrition!
            bool isCampaignPlayer = (g.IsCampaignMode && perspective == CampId.Player);
            double myHpWeight = isCampaignPlayer ? 3.4 : 2.5;
            double oppHpWeight = 3.1;
            double oppUnitMult = isCampaignPlayer ? 1.25 : 1.12;

            score += me.HeartHp * myHpWeight;
            if (me.HeartHp <= 12) score -= (13 - me.HeartHp) * 5.5;
            score -= opp.HeartHp * oppHpWeight;
            if (opp.HeartHp <= 8) score += (9 - opp.HeartHp) * 5.5;

            // Cards in hand (light tie-breaker so expiring energy is spent on useful spells, while ShouldHoldUselessCard prevents waste)
            score += me.Hand.Count * 1.75;
            score -= opp.Hand.Count * 1.35;
            if (me.Aura != null) score += 7.5;
            if (opp.Aura != null) score -= 7.5;
            if (opp.CannotPlayFromHand) score += 16.0;
            score += opp.PendingNextTurnSurcharge * 4.5;
            score += opp.DeferredEnergyLossNextRecharge * 5.0;

            int oppPotentialDamage = opp.AliveUnits()
                .Where(u => !u.Silenced)
                .Sum(u => u.EffectiveAtk * Math.Max(0, u.MaxAttacksPerTurn - (u.HasEntrave ? 1 : 0)));

            // Units evaluation (readyAttackWeight = 1.85 < 3.10 Heart weight so attacks are NEVER skipped, while setup spells enter topK for 2-ply ordering!)
            foreach (UnitInstance u in me.AliveUnits())
            {
                score += ScoreUnit(u, oppPotentialDamage, me.HeartHp <= 14);
                if (includeMidTurnPotential && u.CanDeclareAttack)
                    score += u.EffectiveAtk * u.AttacksRemaining * 1.85;
            }

            foreach (UnitInstance u in opp.AliveUnits())
            {
                score -= ScoreUnit(u, 6, opp.HeartHp <= 14) * oppUnitMult;
            }

            // Mid-turn unspent energy potential if playable cards exist
            if (includeMidTurnPotential && me.Hand.Count > 0 && me.Energy > 0)
            {
                bool canSpendMore = me.Hand.Any(c => c.Cost <= me.Energy);
                if (canSpendMore)
                    score += me.Energy * 2.1;
            }

            return score;
        }

        private static double ScoreUnit(UnitInstance u, int incomingThreat, bool lowHeart)
        {
            double v = 4.5;
            int activeCharges = Math.Max(0, u.MaxAttacksPerTurn - (u.HasEntrave ? 1 : 0));
            double atkVal = u.EffectiveAtk * Math.Max(1, u.MaxAttacksPerTurn) * 2.8;
            if (u.Silenced) atkVal *= 0.45;
            else if (u.HasEntrave) atkVal -= u.EffectiveAtk * 1.3;

            v += atkVal;
            v += u.CurrentHp * 1.65;

            if (u.HasGarde) v += 5.5 + (lowHeart ? 6.0 : 0) + incomingThreat * 0.35;
            if (u.DamageReduction > 0) v += u.DamageReduction * 3.8;
            if (u.HasEsquive) v += 5.2;
            if (u.CanBypassGarde) v += 3.5;
            if (u.HasTurnStartGrowth) v += 5.5;
            if (u.HasPoisonOnHit) v += 3.2;
            if (u.EndTurnHeartHeal > 0) v += u.EndTurnHeartHeal * 4.5;
            if (u.Equipment != null) v += 5.8;
            v -= u.PoisonTurns * 1.4;

            return v;
        }

        public static List<GameAction> EnumerateCandidateActions(GameEngine g, CampId camp)
        {
            List<GameAction> list = new List<GameAction>();
            if (g.IsGameOver || g.ActiveCamp != camp) return list;

            PlayerState me = g.GetState(camp);
            PlayerState opp = g.GetOpponent(camp);

            // 1. Attacks from ready units
            for (int s = 0; s < 5; s++)
            {
                UnitInstance u = me.Slots[s];
                if (u == null || !u.CanDeclareAttack) continue;

                string reason;
                if (g.CanAttackHeart(camp, s, out reason))
                    list.Add(new GameAction { Kind = ActionKind.Attack, Actor = camp, SlotIndex = s, TargetSlot1 = -1 });

                List<int> validTargets = g.GetValidAttackTargetSlots(camp, s);
                for (int k = 0; k < validTargets.Count; k++)
                {
                    int ts = validTargets[k];
                    UnitInstance tgt = opp.Slots[ts];
                    // Skip 0-damage non-Esquive attacks into Bouclier
                    if (!tgt.HasEsquive && Math.Max(0, u.EffectiveAtk - tgt.DamageReduction) == 0)
                        continue;
                    list.Add(new GameAction { Kind = ActionKind.Attack, Actor = camp, SlotIndex = s, TargetSlot1 = ts });
                }
            }

            // 2. Playable cards from hand
            int[] preferredFreeSlots = { 2, 1, 3, 0, 4 };
            List<int> destSlots = new List<int>();
            for (int k = 0; k < preferredFreeSlots.Length; k++)
            {
                if (me.Slots[preferredFreeSlots[k]] == null)
                {
                    destSlots.Add(preferredFreeSlots[k]);
                    break; // One empty slot suffices unless position-sensitive
                }
            }
            // Also consider leftmost empty slot for Joao talent / Arthur Serment if different
            if (me.Slots[0] == null && !destSlots.Contains(0))
                destSlots.Add(0);

            // If board is completely full, only consider sacrificing weakest unit
            if (destSlots.Count == 0)
            {
                UnitInstance weakest = me.AliveUnits()
                    .OrderBy(u => u.EffectiveAtk * 2 + u.CurrentHp + (u.HasGarde ? 6 : 0))
                    .FirstOrDefault();
                if (weakest != null) destSlots.Add(weakest.SlotIndex);
            }

            // In Campaign Ordinary encounters, generic patrol minions deploy at most 1 card per turn (Elites & Bosses deploy unlimited cards!)
            if (camp == CampId.Bot && g.IsCampaignMode &&
                (g.Tier == EncounterTier.Ordinary1 || g.Tier == EncounterTier.Ordinary2) &&
                me.CardsPlayedThisTurn >= 1)
            {
                return list;
            }

            List<int> enemySlots = opp.AliveUnits().Select(u => u.SlotIndex).ToList();
            List<int> allySlots = me.AliveUnits().Select(u => u.SlotIndex).ToList();

            for (int h = 0; h < me.Hand.Count; h++)
            {
                string r;
                if (!g.CanPlayHandCard(camp, h, out r)) continue;
                CardDef def = me.Hand[h].Def;

                if (def.PlayKind == CardPlayKind.Unit)
                {
                    for (int ds = 0; ds < destSlots.Count; ds++)
                    {
                        int slot = destSlots[ds];
                        AddUnitPlayVariants(g, camp, h, slot, def.Targeting, enemySlots, allySlots, list);
                    }
                }
                else
                {
                    AddSpellOrAttachmentVariants(g, camp, h, def.Targeting, enemySlots, allySlots, list);
                }
            }

            return list;
        }

        private static void AddUnitPlayVariants(
            GameEngine g, CampId camp, int handIdx, int slot, TargetRule rule,
            List<int> enemySlots, List<int> allySlots, List<GameAction> outList)
        {
            switch (rule)
            {
                case TargetRule.None:
                    outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, SlotIndex = slot });
                    break;

                case TargetRule.UnitArrivalOptionalEnemy:
                    if (enemySlots.Count == 0)
                        outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, SlotIndex = slot });
                    else
                        for (int i = 0; i < enemySlots.Count; i++)
                            outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, SlotIndex = slot, TargetSlot1 = enemySlots[i] });
                    break;

                case TargetRule.UnitArrivalOptionalOtherAlly:
                {
                    List<int> others = allySlots.Where(s => s != slot).ToList();
                    if (others.Count == 0)
                        outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, SlotIndex = slot });
                    else
                        for (int i = 0; i < others.Count; i++)
                            outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, SlotIndex = slot, TargetSlot1 = others[i] });
                    break;
                }

                case TargetRule.UnitArrivalOptionalTwoEnemies:
                    if (enemySlots.Count < 2)
                    {
                        outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, SlotIndex = slot });
                    }
                    else
                    {
                        for (int i = 0; i < enemySlots.Count; i++)
                            for (int j = 0; j < enemySlots.Count; j++)
                                if (i != j)
                                    outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, SlotIndex = slot, TargetSlot1 = enemySlots[i], TargetSlot2 = enemySlots[j] });
                    }
                    break;

                case TargetRule.UnitArrivalInfogeekChoice:
                    outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, SlotIndex = slot, ChoiceBranch = 0 });
                    for (int i = 0; i < enemySlots.Count; i++)
                        outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, SlotIndex = slot, ChoiceBranch = 1, TargetSlot1 = enemySlots[i] });
                    break;
            }
        }

        private static void AddSpellOrAttachmentVariants(
            GameEngine g, CampId camp, int handIdx, TargetRule rule,
            List<int> enemySlots, List<int> allySlots, List<GameAction> outList)
        {
            PlayerState me = g.GetState(camp);

            switch (rule)
            {
                case TargetRule.None:
                    outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx });
                    break;

                case TargetRule.SingleEnemyUnit:
                    for (int i = 0; i < enemySlots.Count; i++)
                        outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, TargetSlot1 = enemySlots[i] });
                    break;

                case TargetRule.TwoDistinctEnemyUnits:
                    for (int i = 0; i < enemySlots.Count; i++)
                        for (int j = i + 1; j < enemySlots.Count; j++)
                            outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, TargetSlot1 = enemySlots[i], TargetSlot2 = enemySlots[j] });
                    break;

                case TargetRule.OneOrTwoDistinctEnemyUnits:
                    if (enemySlots.Count == 1)
                    {
                        outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, TargetSlot1 = enemySlots[0] });
                    }
                    else
                    {
                        for (int i = 0; i < enemySlots.Count; i++)
                            for (int j = i + 1; j < enemySlots.Count; j++)
                                outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, TargetSlot1 = enemySlots[i], TargetSlot2 = enemySlots[j] });
                    }
                    break;

                case TargetRule.SingleAlliedUnit:
                    for (int i = 0; i < allySlots.Count; i++)
                        outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, TargetSlot1 = allySlots[i] });
                    break;

                case TargetRule.SingleAlliedUnitWithoutEquipment:
                    for (int i = 0; i < allySlots.Count; i++)
                        if (me.Slots[allySlots[i]].Equipment == null)
                            outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, TargetSlot1 = allySlots[i] });
                    break;

                case TargetRule.SingleAlliedUnitWithoutEsquive:
                    for (int i = 0; i < allySlots.Count; i++)
                        if (!me.Slots[allySlots[i]].HasEsquive)
                            outList.Add(new GameAction { Kind = ActionKind.PlayCard, Actor = camp, HandIndex = handIdx, TargetSlot1 = allySlots[i] });
                    break;
            }
        }

        private static string DescribeAction(GameEngine g, GameAction act)
        {
            PlayerState me = g.GetState(act.Actor);
            PlayerState opp = g.GetOpponent(act.Actor);
            if (act.Kind == ActionKind.EndTurn)
                return me.DisplayName + " termine son tour.";
            if (act.Kind == ActionKind.PlayCard && act.HandIndex >= 0 && act.HandIndex < me.Hand.Count)
                return me.DisplayName + " joue « " + me.Hand[act.HandIndex].DisplayName + " ».";
            if (act.Kind == ActionKind.Attack && act.SlotIndex >= 0 && me.Slots[act.SlotIndex] != null)
            {
                string atkName = me.Slots[act.SlotIndex].DisplayName;
                string tgt = act.TargetSlot1 < 0 ? "votre Cœur" : ("« " + opp.Slots[act.TargetSlot1].DisplayName + " »");
                return "« " + atkName + " » attaque " + tgt + ".";
            }
            return "";
        }
    }
}
