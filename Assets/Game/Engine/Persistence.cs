using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace ArthurCoeurDePierre
{
    public sealed class PlayerProfile
    {
        public const int CurrentVersion = 2;

        public ChampionId LastSelectedChampion { get; set; }
        public ChampionId? LastSelectedOpponent { get; set; } // null = Random
        public GameModeKind PreferredDuelMode { get; set; }
        public BotDifficulty PreferredDifficulty { get; set; }

        // Settings
        public bool SoundEnabled { get; set; }
        public int SoundVolumePercent { get; set; } // 0..100 (volume général)
        public int MusicVolumePercent { get; set; }
        public int AmbienceVolumePercent { get; set; }
        public int EffectsVolumePercent { get; set; }
        public bool ReducedAnimations { get; set; }
        public bool FastEnemySpeed { get; set; }
        public bool TutorialCompleted { get; set; }

        // Career stats
        public int DuelGamesPlayed { get; set; }
        public int DuelWins { get; set; }
        public int DuelLosses { get; set; }
        public int CurrentStreak { get; set; }
        public int BestStreak { get; set; }
        public int CampaignsStarted { get; set; }
        public int CampaignsWon { get; set; }

        // One saved 20-card constructed deck per Champion
        public Dictionary<ChampionId, Dictionary<string, int>> ConstructedDecks { get; set; }

        public PlayerProfile()
        {
            LastSelectedChampion = ChampionId.Arthur;
            LastSelectedOpponent = null;
            PreferredDuelMode = GameModeKind.QuickDuel10;
            PreferredDifficulty = BotDifficulty.Chevalier;

            SoundEnabled = true;
            SoundVolumePercent = 80;
            MusicVolumePercent = 55;
            AmbienceVolumePercent = 60;
            EffectsVolumePercent = 90;
            ReducedAnimations = false;
            FastEnemySpeed = false;
            TutorialCompleted = false;

            ConstructedDecks = new Dictionary<ChampionId, Dictionary<string, int>>();
            foreach (ChampionDef cd in ChampionCatalog.All)
                ConstructedDecks[cd.Id] = DeckPresets.CreatePreset1SignaturePlus(cd.Id);
        }

        public Dictionary<string, int> GetConstructedDeck(ChampionId champ)
        {
            Dictionary<string, int> d;
            if (!ConstructedDecks.TryGetValue(champ, out d) || d == null)
            {
                d = DeckPresets.CreatePreset1SignaturePlus(champ);
                ConstructedDecks[champ] = d;
            }
            return d;
        }

        public void RecordDuelResult(bool won)
        {
            DuelGamesPlayed++;
            if (won)
            {
                DuelWins++;
                CurrentStreak++;
                if (CurrentStreak > BestStreak) BestStreak = CurrentStreak;
            }
            else
            {
                DuelLosses++;
                CurrentStreak = 0;
            }
            Save();
        }

        public static string GetAppSaveDir()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ArthurCoeurDePierre");
        }

        public static string GetProfilePath()
        {
            return Path.Combine(GetAppSaveDir(), "profile_v2.sav");
        }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("VERSION=" + CurrentVersion);
                sb.AppendLine("LastChamp=" + LastSelectedChampion);
                sb.AppendLine("LastOpp=" + (LastSelectedOpponent.HasValue ? LastSelectedOpponent.Value.ToString() : "Random"));
                sb.AppendLine("DuelMode=" + PreferredDuelMode);
                sb.AppendLine("Diff=" + PreferredDifficulty);
                sb.AppendLine("Sound=" + SoundEnabled);
                sb.AppendLine("Volume=" + SoundVolumePercent);
                sb.AppendLine("VolMusic=" + MusicVolumePercent);
                sb.AppendLine("VolAmbience=" + AmbienceVolumePercent);
                sb.AppendLine("VolEffects=" + EffectsVolumePercent);
                sb.AppendLine("ReducedAnim=" + ReducedAnimations);
                sb.AppendLine("FastEnemy=" + FastEnemySpeed);
                sb.AppendLine("TutorialDone=" + TutorialCompleted);
                sb.AppendLine("DuelPlayed=" + DuelGamesPlayed);
                sb.AppendLine("DuelWins=" + DuelWins);
                sb.AppendLine("DuelLosses=" + DuelLosses);
                sb.AppendLine("CurStreak=" + CurrentStreak);
                sb.AppendLine("BestStreak=" + BestStreak);
                sb.AppendLine("CampStarted=" + CampaignsStarted);
                sb.AppendLine("CampWon=" + CampaignsWon);

                foreach (KeyValuePair<ChampionId, Dictionary<string, int>> kv in ConstructedDecks)
                {
                    string encoded = string.Join(",", kv.Value.Where(x => x.Value > 0).Select(x => x.Key + ":" + x.Value));
                    sb.AppendLine("Deck." + kv.Key + "=" + encoded);
                }

                sb.AppendLine("END_SAVE=OK");
                AtomicFileStore.WriteAtomic(GetProfilePath(), sb.ToString());
            }
            catch
            {
                // Non-fatal in read-only sandbox environments
            }
        }

        public static PlayerProfile Load()
        {
            PlayerProfile p = new PlayerProfile();
            string v2Path = GetProfilePath();
            string content = AtomicFileStore.ReadWithBackupFallback(v2Path);

            if (!string.IsNullOrEmpty(content))
            {
                if (TryParseV2(content, p))
                    return p;
            }

            // Migrate legacy v1 profile.cfg if present!
            string legacyPath = Path.Combine(GetAppSaveDir(), "profile.cfg");
            if (File.Exists(legacyPath))
            {
                TryMigrateLegacyV1(legacyPath, p);
                p.Save();
            }

            return p;
        }

        private static bool TryParseV2(string text, PlayerProfile p)
        {
            try
            {
                string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                if (!lines.Any(l => l.Trim() == "END_SAVE=OK")) return false;

                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();

                    ChampionId cid;
                    GameModeKind gmk;
                    BotDifficulty bd;
                    bool b;
                    int n;

                    if (k == "LastChamp" && Enum.TryParse(v, out cid)) p.LastSelectedChampion = cid;
                    else if (k == "LastOpp") p.LastSelectedOpponent = (v == "Random" || !Enum.TryParse(v, out cid)) ? (ChampionId?)null : cid;
                    else if (k == "DuelMode" && Enum.TryParse(v, out gmk)) p.PreferredDuelMode = gmk;
                    else if (k == "Diff" && Enum.TryParse(v, out bd)) p.PreferredDifficulty = bd;
                    else if (k == "Sound" && bool.TryParse(v, out b)) p.SoundEnabled = b;
                    else if (k == "Volume" && int.TryParse(v, out n)) p.SoundVolumePercent = Math.Max(0, Math.Min(100, n));
                    else if (k == "VolMusic" && int.TryParse(v, out n)) p.MusicVolumePercent = Math.Max(0, Math.Min(100, n));
                    else if (k == "VolAmbience" && int.TryParse(v, out n)) p.AmbienceVolumePercent = Math.Max(0, Math.Min(100, n));
                    else if (k == "VolEffects" && int.TryParse(v, out n)) p.EffectsVolumePercent = Math.Max(0, Math.Min(100, n));
                    else if (k == "ReducedAnim" && bool.TryParse(v, out b)) p.ReducedAnimations = b;
                    else if (k == "FastEnemy" && bool.TryParse(v, out b)) p.FastEnemySpeed = b;
                    else if (k == "TutorialDone" && bool.TryParse(v, out b)) p.TutorialCompleted = b;
                    else if (k == "DuelPlayed" && int.TryParse(v, out n)) p.DuelGamesPlayed = n;
                    else if (k == "DuelWins" && int.TryParse(v, out n)) p.DuelWins = n;
                    else if (k == "DuelLosses" && int.TryParse(v, out n)) p.DuelLosses = n;
                    else if (k == "CurStreak" && int.TryParse(v, out n)) p.CurrentStreak = n;
                    else if (k == "BestStreak" && int.TryParse(v, out n)) p.BestStreak = n;
                    else if (k == "CampStarted" && int.TryParse(v, out n)) p.CampaignsStarted = n;
                    else if (k == "CampWon" && int.TryParse(v, out n)) p.CampaignsWon = n;
                    else if (k.StartsWith("Deck."))
                    {
                        string cName = k.Substring(5);
                        if (Enum.TryParse(cName, out cid))
                        {
                            Dictionary<string, int> d = ParseDeckCounts(v);
                            string err;
                            if (DeckPresets.ValidateConstructedDeck(cid, d, out err))
                                p.ConstructedDecks[cid] = d;
                        }
                    }
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static Dictionary<string, int> ParseDeckCounts(string encoded)
        {
            Dictionary<string, int> d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(encoded)) return d;
            string[] parts = encoded.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string[] kv = parts[i].Split(':');
                int cnt;
                if (kv.Length == 2 && int.TryParse(kv[1], out cnt) && cnt > 0)
                    d[kv[0].Trim()] = cnt;
            }
            return d;
        }

        private static void TryMigrateLegacyV1(string legacyPath, PlayerProfile p)
        {
            try
            {
                Dictionary<string, string> legacyMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    { "TransformationEnDiable", "A01" },
                    { "PropagationDeLaDepression", "A02" },
                    { "Ego", "A03" },
                    { "InvocationDeLaGothmommy", "A04" },
                    { "InvocationDeLily", "A05" },
                    { "Mute", "A06" },
                    { "ProtectionDeLily", "A07" },
                    { "BouclierDemoniaque", "A08" },
                    { "EmbrouilleAvecLeDaron", "A09" },
                    { "PlusDeVoiture", "A10" },
                    { "MercenaireDesRuines", "N01" },
                    { "SentinelleDeRonce", "N02" },
                    { "ChevalierDuCrepuscule", "N03" },
                    { "CaliceDeCendre", "N04" }
                };

                Dictionary<string, int> arthurDeck = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (string raw in File.ReadAllLines(legacyPath, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    bool b; int n; BotDifficulty bd;

                    if (k == "Difficulty" && Enum.TryParse(v, out bd)) p.PreferredDifficulty = bd;
                    else if (k == "Sound" && bool.TryParse(v, out b)) p.SoundEnabled = b;
                    else if (k == "GamesPlayed" && int.TryParse(v, out n)) p.DuelGamesPlayed = n;
                    else if (k == "Wins" && int.TryParse(v, out n)) p.DuelWins = n;
                    else if (k == "Losses" && int.TryParse(v, out n)) p.DuelLosses = n;
                    else if (k == "CurrentStreak" && int.TryParse(v, out n)) p.CurrentStreak = n;
                    else if (k == "BestStreak" && int.TryParse(v, out n)) p.BestStreak = n;
                    else if (k.StartsWith("Card."))
                    {
                        string oldName = k.Substring(5);
                        string mapped;
                        if (legacyMap.TryGetValue(oldName, out mapped) && int.TryParse(v, out n) && n > 0)
                            arthurDeck[mapped] = n;
                    }
                }

                string err;
                if (DeckPresets.ValidateConstructedDeck(ChampionId.Arthur, arthurDeck, out err))
                    p.ConstructedDecks[ChampionId.Arthur] = arthurDeck;
            }
            catch { }
        }
    }

    public static class AtomicFileStore
    {
        public static void WriteAtomic(string targetPath, string content)
        {
            string dir = Path.GetDirectoryName(targetPath);
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string tmpPath = targetPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tmpPath, content, Encoding.UTF8);
                if (File.Exists(targetPath))
                    File.Replace(tmpPath, targetPath, targetPath + ".bak");
                else
                    File.Move(tmpPath, targetPath);
            }
            finally
            {
                if (File.Exists(tmpPath)) File.Delete(tmpPath);
            }
        }

        public static string ReadWithBackupFallback(string targetPath, out bool usedBackup, out bool hadCorruption)
        {
            usedBackup = false;
            hadCorruption = false;
            string bakPath = targetPath + ".bak";

            if (File.Exists(targetPath))
            {
                try
                {
                    string txt = File.ReadAllText(targetPath, Encoding.UTF8);
                    if (txt.Contains("VERSION=2") && txt.Contains("END_SAVE=OK"))
                        return txt;

                    // Corrupted primary save: preserve as .corrupt for diagnosis!
                    hadCorruption = true;
                    string corruptPath = targetPath + ".corrupt";
                    File.Copy(targetPath, corruptPath, true);
                }
                catch
                {
                    hadCorruption = true;
                }
            }

            if (File.Exists(bakPath))
            {
                try
                {
                    string btxt = File.ReadAllText(bakPath, Encoding.UTF8);
                    if (btxt.Contains("VERSION=2") && btxt.Contains("END_SAVE=OK"))
                    {
                        usedBackup = true;
                        return btxt;
                    }
                }
                catch { }
            }

            return null;
        }

        public static string ReadWithBackupFallback(string targetPath)
        {
            bool u, c;
            return ReadWithBackupFallback(targetPath, out u, out c);
        }
    }

    public static class CampaignSaveStore
    {
        public static string GetCampaignSavePath()
        {
            return Path.Combine(PlayerProfile.GetAppSaveDir(), "campaign_v2.sav");
        }

        public static bool HasValidCampaignSave()
        {
            CampaignRun run;
            GameEngine combat;
            bool recovered;
            return TryLoad(out run, out combat, out recovered) &&
                run.Phase != CampaignPhase.EpilogueVictory && run.Phase != CampaignPhase.DefeatSummary;
        }

        public static void DeleteActiveCampaignSave()
        {
            try
            {
                string p = GetCampaignSavePath();
                if (File.Exists(p)) File.Delete(p);
                if (File.Exists(p + ".bak")) File.Delete(p + ".bak");
            }
            catch { }
        }

        public static void Save(CampaignRun run, GameEngine activeCombat = null, string customPath = null)
        {
            if (run == null) return;
            try
            {
                string serialized = SerializeToText(run, activeCombat);
                AtomicFileStore.WriteAtomic(customPath ?? GetCampaignSavePath(), serialized);
            }
            catch { }
        }

        public static bool TryLoad(out CampaignRun run, out GameEngine restoredCombat, out bool recoveredFromBackup, string customPath = null)
        {
            run = null;
            restoredCombat = null;
            bool hadCorrupt;
            string txt = AtomicFileStore.ReadWithBackupFallback(customPath ?? GetCampaignSavePath(), out recoveredFromBackup, out hadCorrupt);
            if (string.IsNullOrEmpty(txt)) return false;

            if (TryDeserializeFromText(txt, out run, out restoredCombat)) return true;
            if (recoveredFromBackup) return false;
            string path = customPath ?? GetCampaignSavePath();
            try
            {
                File.Copy(path, path + ".corrupt", true);
                if (File.Exists(path + ".bak") && TryDeserializeFromText(File.ReadAllText(path + ".bak", Encoding.UTF8), out run, out restoredCombat))
                {
                    recoveredFromBackup = true;
                    return true;
                }
            }
            catch (IOException) { }
            return false;
        }

        public static string SerializeToText(CampaignRun run, GameEngine g)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("VERSION=2");
            sb.AppendLine("RunId=" + Esc(run.RunId));
            sb.AppendLine("MasterSeed=" + run.MasterSeed.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("RngState=" + run.Rng.State.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("Hero=" + run.Hero);
            sb.AppendLine("Diff=" + run.Difficulty);
            sb.AppendLine("Rivals=" + string.Join(",", run.RivalOrder));
            sb.AppendLine("Act=" + run.ActNumber);
            sb.AppendLine("Halt=" + run.HaltNumber);
            sb.AppendLine("Phase=" + run.Phase);
            sb.AppendLine("Node=" + run.CurrentNode);
            sb.AppendLine("HeartHp=" + run.HeartHp);
            sb.AppendLine("MaxHeartHp=" + run.MaxHeartHp);
            sb.AppendLine("Gold=" + run.Gold);
            sb.AppendLine("Deck=" + EncodeCards(run.Deck));
            sb.AppendLine("Relics=" + string.Join(",", run.Relics));
            sb.AppendLine("History=" + string.Join("|", run.PathHistory.Select(Esc)));
            sb.AppendLine("Reserved=" + (run.ReservedCardDefId ?? ""));
            sb.AppendLine("CombatsWon=" + run.CombatsWon);
            sb.AppendLine("TotalTurns=" + run.TotalTurnsPlayed);
            sb.AppendLine("Fissures=" + run.CombatsEndedByFissure);
            sb.AppendLine("PlayedStats=" + string.Join(",", run.CardsPlayedTotal.Select(kv => kv.Key + ":" + kv.Value)));
            sb.AppendLine("DefeatReason=" + Esc(run.DefeatReason ?? ""));
            sb.AppendLine("Recorded=" + run.ResultRecordedInProfile);

            // Rewards
            sb.AppendLine("RewardCount=" + run.CurrentRewards.Count);
            for (int i = 0; i < run.CurrentRewards.Count; i++)
            {
                RewardOption r = run.CurrentRewards[i];
                sb.AppendLine("Reward." + i + "=" + r.Kind + "|" + (r.CardDefId ?? "") + "|" + (r.TargetDeckInstanceUid ?? "") + "|" + r.GoldAmount + "|" + r.Claimed);
            }
            sb.AppendLine("BossRelics=" + string.Join(",", run.BossRelicChoices));

            if (run.CurrentMerchant != null)
            {
                MerchantState m = run.CurrentMerchant;
                sb.AppendLine("Merchant=" + (m.NeutralCardId ?? "") + "|" + m.NeutralSold + "|" + (m.RivalCardId ?? "") + "|" + m.RivalSold + "|" + m.RemovalUsed + "|" + m.UpgradeUsed + "|" + m.TicketDiscountUsedThisVisit);
            }

            if (run.CurrentEvent != null)
            {
                EventState ev = run.CurrentEvent;
                sb.AppendLine("Event=" + ev.Territory + "|" + (ev.OfferedRivalCardId ?? "") + "|" + string.Join(",", ev.CanalPreviewCardIds));
            }

            // Full mid-combat snapshot
            bool hasCombat = (run.Phase == CampaignPhase.InCombat && g != null);
            sb.AppendLine("HasCombat=" + hasCombat);
            if (hasCombat)
            {
                sb.AppendLine("C.Rng=" + g.Rng.State.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("C.Diff=" + g.Difficulty);
                sb.AppendLine("C.Tier=" + g.Tier);
                sb.AppendLine("C.Intro=" + g.IsFirstCampaignIntroEncounter);
                sb.AppendLine("C.First=" + g.FirstPlayer);
                sb.AppendLine("C.Active=" + g.ActiveCamp);
                sb.AppendLine("C.Round=" + g.RoundNumber);
                sb.AppendLine("C.NextUid=" + g.NextUnitUid);
                sb.AppendLine("C.Over=" + g.IsGameOver);
                sb.AppendLine("C.Winner=" + (g.Winner.HasValue ? g.Winner.Value.ToString() : "None"));
                sb.AppendLine("C.Fissure=" + g.EndedByFissure);
                sb.AppendLine("C.Scry=" + (g.PendingScryCamp.HasValue ? g.PendingScryCamp.Value.ToString() : "None"));
                sb.AppendLine("C.IntentIdx=" + g.IntentionStepIndex);
                sb.AppendLine("C.BossMid=" + g.BossMidLifeOverrideUsed);
                sb.AppendLine("C.Played=" + string.Join(",", g.PlayerCardsPlayedCount.Select(kv => kv.Key + ":" + kv.Value)));

                sb.AppendLine("C.KillingBlow=" + Esc(g.LastKillingBlowDescription));
                sb.AppendLine("C.LogCount=" + g.Logs.Count);
                for (int i = 0; i < g.Logs.Count; i++)
                {
                    LogEntry entry = g.Logs[i];
                    sb.AppendLine("C.Log." + i + "=" + entry.RoundNumber + "|" + entry.Actor + "|" + entry.IsHighlight + "|" + Esc(entry.Text));
                }

                if (g.ActiveIntention != null)
                {
                    TerrainIntention ti = g.ActiveIntention;
                    sb.AppendLine("C.Intent=" + ti.Territory + "|" + ti.Code + "|" + Esc(ti.Title) + "|" + Esc(ti.Description) + "|" + ti.IsInterceptableByGarde + "|" + ti.LockedUnitUid + "|" + Esc(ti.LockedUnitName ?? "") + "|" + ti.LockedSlot);
                }

                WritePlayerState(sb, "P", g.Player);
                WritePlayerState(sb, "B", g.Bot);
            }

            sb.AppendLine("END_SAVE=OK");
            return sb.ToString();
        }

        private static void WritePlayerState(StringBuilder sb, string pfx, PlayerState s)
        {
            sb.AppendLine(pfx + ".Champ=" + s.Champion);
            sb.AppendLine(pfx + ".Name=" + Esc(s.DisplayName));
            sb.AppendLine(pfx + ".Hp=" + s.HeartHp + "/" + s.MaxHeartHp);
            sb.AppendLine(pfx + ".En=" + s.Energy + "/" + s.MaxEnergy + "/" + s.TurnsStarted + "/" + s.EnergySpentThisTurn);
            sb.AppendLine(pfx + ".Pen=" + s.CannotPlayFromHand + "|" + s.FirstCardSurcharge + "|" + s.PendingNextTurnSurcharge + "|" + s.DeferredEnergyLossNextRecharge);
            sb.AppendLine(pfx + ".Flags=" + s.TalentActive + "|" + s.TalentTriggeredThisWindow + "|" + s.MediatorUsedThisCombat + "|" + s.FilDeCuivreUsedThisCombat + "|" + s.BrocheUsedThisCombat + "|" + s.UnitsPlayedTurn1);
            sb.AppendLine(pfx + ".Relics=" + string.Join(",", s.Relics));
            sb.AppendLine(pfx + ".Draw=" + EncodeCards(s.DrawPile));
            sb.AppendLine(pfx + ".Disc=" + EncodeCards(s.DiscardPile));
            sb.AppendLine(pfx + ".Hand=" + EncodeCards(s.Hand));
            sb.AppendLine(pfx + ".Aura=" + (s.Aura != null ? EncodeSingleCard(s.Aura) : ""));

            for (int i = 0; i < 5; i++)
            {
                UnitInstance u = s.Slots[i];
                if (u == null) continue;
                string mods = string.Join(";", u.TempAtkMods.Select(m => m.Delta + "@" + m.ExpiresAtEndOfCampTurn + "@" + Esc(m.Source ?? "")));
                string eq = u.Equipment != null ? EncodeSingleCard(u.Equipment) : "";
                sb.AppendLine(pfx + ".Slot." + i + "=" + string.Join("|", new string[]
                {
                    u.CombatUnitUid.ToString(),
                    EncodeSingleCard(u.SourceCard),
                    u.DisplayDef.Id,
                    u.BaseAtk.ToString(), u.BaseHp.ToString(),
                    u.PermBonusAtk.ToString(), u.PermBonusHp.ToString(), u.CurrentHp.ToString(),
                    u.HasGarde.ToString(), u.DamageReduction.ToString(), u.MaxAttacksPerTurn.ToString(),
                    u.CanBypassGarde.ToString(), u.TempBypassGardeThisTurn.ToString(),
                    u.HasEsquive.ToString(), u.HasTurnStartGrowth.ToString(), u.HasPoisonOnHit.ToString(),
                    u.EndTurnHeartHeal.ToString(),
                    u.AttacksRemaining.ToString(), u.Silenced.ToString(), u.HasEntrave.ToString(),
                    u.PoisonTurns.ToString(), u.ArrivedThisTurn.ToString(),
                    eq, mods
                }));
            }
        }

        public static bool TryDeserializeFromText(string text, out CampaignRun run, out GameEngine combat)
        {
            run = null;
            combat = null;
            try
            {
                Dictionary<string, string> map = new Dictionary<string, string>();
                string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                if (!lines.Any(l => l.Trim() == "END_SAVE=OK")) return false;

                for (int i = 0; i < lines.Length; i++)
                {
                    int eq = lines[i].IndexOf('=');
                    if (eq > 0)
                        map[lines[i].Substring(0, eq).Trim()] = lines[i].Substring(eq + 1).Trim();
                }

                CampaignRun r = new CampaignRun
                {
                    RunId = Unesc(Get(map, "RunId")),
                    MasterSeed = ulong.Parse(Get(map, "MasterSeed", "1"), CultureInfo.InvariantCulture),
                    Rng = new DeterministicRng(ulong.Parse(Get(map, "RngState", "1"), CultureInfo.InvariantCulture)),
                    Hero = (ChampionId)Enum.Parse(typeof(ChampionId), Get(map, "Hero", "Arthur")),
                    Difficulty = (BotDifficulty)Enum.Parse(typeof(BotDifficulty), Get(map, "Diff", "Chevalier")),
                    ActNumber = int.Parse(Get(map, "Act", "1")),
                    HaltNumber = int.Parse(Get(map, "Halt", "1")),
                    Phase = (CampaignPhase)Enum.Parse(typeof(CampaignPhase), Get(map, "Phase", "MapChoice")),
                    CurrentNode = (HaltNodeKind)Enum.Parse(typeof(HaltNodeKind), Get(map, "Node", "Ordinary1")),
                    HeartHp = int.Parse(Get(map, "HeartHp", "35")),
                    MaxHeartHp = int.Parse(Get(map, "MaxHeartHp", "35")),
                    Gold = int.Parse(Get(map, "Gold", "12")),
                    Deck = DecodeCards(Get(map, "Deck")),
                    ReservedCardDefId = EmptyToNull(Get(map, "Reserved")),
                    CombatsWon = int.Parse(Get(map, "CombatsWon", "0")),
                    TotalTurnsPlayed = int.Parse(Get(map, "TotalTurns", "0")),
                    CombatsEndedByFissure = int.Parse(Get(map, "Fissures", "0")),
                    DefeatReason = Unesc(Get(map, "DefeatReason")),
                    ResultRecordedInProfile = bool.Parse(Get(map, "Recorded", "false"))
                };

                foreach (string rv in Get(map, "Rivals").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    r.RivalOrder.Add((ChampionId)Enum.Parse(typeof(ChampionId), rv));
                foreach (string rl in Get(map, "Relics").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    r.Relics.Add((RelicId)Enum.Parse(typeof(RelicId), rl));
                foreach (string hs in Get(map, "History").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
                    r.PathHistory.Add(Unesc(hs));
                foreach (string ps in Get(map, "PlayedStats").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] kv = ps.Split(':');
                    if (kv.Length == 2) r.CardsPlayedTotal[kv[0]] = int.Parse(kv[1]);
                }

                int rwCount = int.Parse(Get(map, "RewardCount", "0"));
                for (int i = 0; i < rwCount; i++)
                {
                    string[] pts = Get(map, "Reward." + i).Split('|');
                    if (pts.Length >= 5)
                    {
                        r.CurrentRewards.Add(new RewardOption
                        {
                            Kind = (RewardOptionKind)Enum.Parse(typeof(RewardOptionKind), pts[0]),
                            CardDefId = EmptyToNull(pts[1]),
                            TargetDeckInstanceUid = EmptyToNull(pts[2]),
                            GoldAmount = int.Parse(pts[3]),
                            Claimed = bool.Parse(pts[4])
                        });
                    }
                }
                foreach (string br in Get(map, "BossRelics").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    r.BossRelicChoices.Add((RelicId)Enum.Parse(typeof(RelicId), br));

                string merchStr = Get(map, "Merchant");
                if (!string.IsNullOrEmpty(merchStr))
                {
                    string[] mp = merchStr.Split('|');
                    r.CurrentMerchant = new MerchantState
                    {
                        NeutralCardId = EmptyToNull(mp[0]),
                        NeutralSold = bool.Parse(mp[1]),
                        RivalCardId = EmptyToNull(mp[2]),
                        RivalSold = bool.Parse(mp[3]),
                        RemovalUsed = bool.Parse(mp[4]),
                        UpgradeUsed = bool.Parse(mp[5]),
                        TicketDiscountUsedThisVisit = bool.Parse(mp[6])
                    };
                }

                string evStr = Get(map, "Event");
                if (!string.IsNullOrEmpty(evStr))
                {
                    string[] ep = evStr.Split('|');
                    r.CurrentEvent = new EventState
                    {
                        Territory = (ChampionId)Enum.Parse(typeof(ChampionId), ep[0]),
                        OfferedRivalCardId = EmptyToNull(ep[1]),
                        CanalPreviewCardIds = ep.Length > 2 ? ep[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList() : new List<string>()
                    };
                }

                if (bool.Parse(Get(map, "HasCombat", "false")))
                {
                    GameEngine g = new GameEngine(ulong.Parse(Get(map, "C.Rng", "1"), CultureInfo.InvariantCulture))
                    {
                        Mode = GameModeKind.Campaign,
                        Difficulty = (BotDifficulty)Enum.Parse(typeof(BotDifficulty), Get(map, "C.Diff", "Chevalier")),
                        Tier = (EncounterTier)Enum.Parse(typeof(EncounterTier), Get(map, "C.Tier", "Ordinary1")),
                        IsFirstCampaignIntroEncounter = bool.Parse(Get(map, "C.Intro", "false")),
                        FirstPlayer = (CampId)Enum.Parse(typeof(CampId), Get(map, "C.First", "Player")),
                        ActiveCamp = (CampId)Enum.Parse(typeof(CampId), Get(map, "C.Active", "Player")),
                        RoundNumber = int.Parse(Get(map, "C.Round", "1")),
                        NextUnitUid = int.Parse(Get(map, "C.NextUid", "1")),
                        IsGameOver = bool.Parse(Get(map, "C.Over", "false")),
                        EndedByFissure = bool.Parse(Get(map, "C.Fissure", "false")),
                        IntentionStepIndex = int.Parse(Get(map, "C.IntentIdx", "0")),
                        BossMidLifeOverrideUsed = bool.Parse(Get(map, "C.BossMid", "false"))
                    };

                    string wStr = Get(map, "C.Winner", "None");
                    g.Winner = wStr == "None" ? (CampId?)null : (CampId)Enum.Parse(typeof(CampId), wStr);

                    string scStr = Get(map, "C.Scry", "None");
                    g.PendingScryCamp = scStr == "None" ? (CampId?)null : (CampId)Enum.Parse(typeof(CampId), scStr);

                    foreach (string ps in Get(map, "C.Played").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string[] kv = ps.Split(':');
                        if (kv.Length == 2) g.PlayerCardsPlayedCount[kv[0]] = int.Parse(kv[1]);
                    }

                    string ci = Get(map, "C.Intent");
                    if (!string.IsNullOrEmpty(ci))
                    {
                        string[] ip = ci.Split('|');
                        g.ActiveIntention = new TerrainIntention
                        {
                            Territory = (ChampionId)Enum.Parse(typeof(ChampionId), ip[0]),
                            Code = ip[1][0],
                            Title = Unesc(ip[2]),
                            Description = Unesc(ip[3]),
                            IsInterceptableByGarde = bool.Parse(ip[4]),
                            LockedUnitUid = int.Parse(ip[5]),
                            LockedUnitName = Unesc(ip[6]),
                            LockedSlot = int.Parse(ip[7])
                        };
                    }

                    g.Player = ReadPlayerState(map, "P", CampId.Player);
                    g.Bot = ReadPlayerState(map, "B", CampId.Bot);
                    g.LastKillingBlowDescription = Unesc(Get(map, "C.KillingBlow"));
                    int logCount = int.Parse(Get(map, "C.LogCount", "0"));
                    for (int i = 0; i < logCount; i++)
                    {
                        string[] fields = Get(map, "C.Log." + i).Split('|');
                        g.Logs.Add(new LogEntry { RoundNumber = int.Parse(fields[0]),
                            Actor = (CampId)Enum.Parse(typeof(CampId), fields[1]), IsHighlight = bool.Parse(fields[2]), Text = Unesc(fields[3]) });
                    }
                    combat = g;
                }

                if (Get(map, "VERSION") != "2" || string.IsNullOrEmpty(r.RunId) ||
                    r.ActNumber < 1 || r.ActNumber > 3 || r.HaltNumber < 1 || r.HaltNumber > 5 ||
                    r.RivalOrder.Distinct().Count() != 3 || r.RivalOrder.Count != 3 || r.RivalOrder.Contains(r.Hero) ||
                    r.Deck.Count < 8 || r.Deck.Count > 20) return false;
                run = r;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static PlayerState ReadPlayerState(Dictionary<string, string> map, string pfx, CampId camp)
        {
            ChampionId ch = (ChampionId)Enum.Parse(typeof(ChampionId), Get(map, pfx + ".Champ", "Arthur"));
            string name = Unesc(Get(map, pfx + ".Name", camp.ToString()));
            string[] hp = Get(map, pfx + ".Hp", "35/35").Split('/');
            PlayerState s = new PlayerState(camp, ch, name, int.Parse(hp[1])) { HeartHp = int.Parse(hp[0]) };

            string[] en = Get(map, pfx + ".En", "2/2/1/0").Split('/');
            s.Energy = int.Parse(en[0]);
            s.MaxEnergy = int.Parse(en[1]);
            s.TurnsStarted = int.Parse(en[2]);
            s.EnergySpentThisTurn = int.Parse(en[3]);

            string[] pen = Get(map, pfx + ".Pen", "false|0|0|0").Split('|');
            s.CannotPlayFromHand = bool.Parse(pen[0]);
            s.FirstCardSurcharge = int.Parse(pen[1]);
            s.PendingNextTurnSurcharge = int.Parse(pen[2]);
            s.DeferredEnergyLossNextRecharge = int.Parse(pen[3]);

            string[] fl = Get(map, pfx + ".Flags", "false|false|false|false|false|0").Split('|');
            s.TalentActive = bool.Parse(fl[0]);
            s.TalentTriggeredThisWindow = bool.Parse(fl[1]);
            s.MediatorUsedThisCombat = bool.Parse(fl[2]);
            s.FilDeCuivreUsedThisCombat = bool.Parse(fl[3]);
            s.BrocheUsedThisCombat = bool.Parse(fl[4]);
            s.UnitsPlayedTurn1 = int.Parse(fl[5]);

            foreach (string rl in Get(map, pfx + ".Relics").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                s.Relics.Add((RelicId)Enum.Parse(typeof(RelicId), rl));

            s.DrawPile = DecodeCards(Get(map, pfx + ".Draw"));
            s.DiscardPile = DecodeCards(Get(map, pfx + ".Disc"));
            s.Hand = DecodeCards(Get(map, pfx + ".Hand"));
            string auraStr = Get(map, pfx + ".Aura");
            s.Aura = string.IsNullOrEmpty(auraStr) ? null : DecodeSingleCard(auraStr);

            for (int i = 0; i < 5; i++)
            {
                string sl = Get(map, pfx + ".Slot." + i);
                if (string.IsNullOrEmpty(sl)) continue;
                string[] p = sl.Split('|');
                UnitInstance u = new UnitInstance
                {
                    CombatUnitUid = int.Parse(p[0]),
                    SourceCard = DecodeSingleCard(p[1]),
                    DisplayDef = CardCatalog.Get(p[2]),
                    Owner = camp,
                    SlotIndex = i,
                    BaseAtk = int.Parse(p[3]),
                    BaseHp = int.Parse(p[4]),
                    PermBonusAtk = int.Parse(p[5]),
                    PermBonusHp = int.Parse(p[6]),
                    CurrentHp = int.Parse(p[7]),
                    HasGarde = bool.Parse(p[8]),
                    DamageReduction = int.Parse(p[9]),
                    MaxAttacksPerTurn = int.Parse(p[10]),
                    CanBypassGarde = bool.Parse(p[11]),
                    TempBypassGardeThisTurn = bool.Parse(p[12]),
                    HasEsquive = bool.Parse(p[13]),
                    HasTurnStartGrowth = bool.Parse(p[14]),
                    HasPoisonOnHit = bool.Parse(p[15]),
                    EndTurnHeartHeal = int.Parse(p[16]),
                    AttacksRemaining = int.Parse(p[17]),
                    Silenced = bool.Parse(p[18]),
                    HasEntrave = bool.Parse(p[19]),
                    PoisonTurns = int.Parse(p[20]),
                    ArrivedThisTurn = bool.Parse(p[21]),
                    Equipment = string.IsNullOrEmpty(p[22]) ? null : DecodeSingleCard(p[22])
                };
                if (p.Length > 23 && !string.IsNullOrEmpty(p[23]))
                {
                    foreach (string ms in p[23].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string[] mp = ms.Split('@');
                        u.TempAtkMods.Add(new TimedAtkMod
                        {
                            Delta = int.Parse(mp[0]),
                            ExpiresAtEndOfCampTurn = (CampId)Enum.Parse(typeof(CampId), mp[1]),
                            Source = mp.Length > 2 ? Unesc(mp[2]) : ""
                        });
                    }
                }
                s.Slots[i] = u;
            }
            return s;
        }

        private static string EncodeSingleCard(DeckCardInstance c)
        {
            return c.DefId + "~" + (c.IsUpgraded ? "1" : "0") + "~" + c.InstanceUid;
        }

        private static DeckCardInstance DecodeSingleCard(string s)
        {
            string[] p = s.Split('~');
            return new DeckCardInstance(p[0], p.Length > 1 && p[1] == "1", p.Length > 2 ? p[2] : null);
        }

        private static string EncodeCards(List<DeckCardInstance> list)
        {
            return string.Join(",", list.Select(EncodeSingleCard));
        }

        private static List<DeckCardInstance> DecodeCards(string s)
        {
            List<DeckCardInstance> res = new List<DeckCardInstance>();
            if (string.IsNullOrEmpty(s)) return res;
            foreach (string item in s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                res.Add(DecodeSingleCard(item));
            return res;
        }

        private static string Get(Dictionary<string, string> m, string k, string def = "")
        {
            string v;
            return m.TryGetValue(k, out v) ? v : def;
        }

        private static string EmptyToNull(string s) { return string.IsNullOrEmpty(s) ? null : s; }
        private static string Esc(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("|", "\\p").Replace("\n", "\\n").Replace("\r", ""); }
        private static string Unesc(string s) { return (s ?? "").Replace("\\n", "\n").Replace("\\p", "|").Replace("\\\\", "\\"); }
    }
}
