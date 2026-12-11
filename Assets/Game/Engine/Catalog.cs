using System;
using System.Collections.Generic;
using System.Linq;

namespace ArthurCoeurDePierre
{
    public enum CampId
    {
        Player = 0,
        Bot = 1
    }

    public enum ChampionId
    {
        Arthur = 0,
        Joao = 1,
        Rami = 2,
        Johann = 3
    }

    public enum GameModeKind
    {
        QuickDuel10 = 0,
        ConstructedDuel20 = 1,
        Campaign = 2,
        Tutorial = 3
    }

    public enum BotDifficulty
    {
        Ecuyer = 0,
        Chevalier = 1,
        SeigneurNoir = 2
    }

    public enum CardFamily
    {
        Malus,
        Bonus,
        Attaquant,
        Defenseur,
        Speciale
    }

    public enum CardPlayKind
    {
        Unit,
        ImmediateSpell,
        Aura,
        Equipment
    }

    public enum TargetRule
    {
        None,
        SingleEnemyUnit,
        TwoDistinctEnemyUnits,
        OneOrTwoDistinctEnemyUnits,
        SingleAlliedUnit,
        SingleAlliedUnitWithoutEquipment,
        SingleAlliedUnitWithoutEsquive,
        UnitArrivalOptionalEnemy,          // A06 Mute
        UnitArrivalOptionalOtherAlly,      // R06 Parler en arabe
        UnitArrivalOptionalTwoEnemies,     // H05 Yohann
        UnitArrivalInfogeekChoice          // J05 Infogeek (Draw 1 OR 1 dmg to enemy unit)
    }

    public enum RelicId
    {
        EclatPoli,
        TicketFroisse,
        MediatorFendu,
        FilDeCuivre,
        PieceTrouee,
        BrocheDeRonce
    }

    public sealed class ChampionDef
    {
        public ChampionId Id { get; private set; }
        public string Key { get; private set; }
        public string Name { get; private set; }
        public string TerritoryName { get; private set; }
        public string SpriteResource { get; private set; }
        public string ShortWinPlan { get; private set; }
        public string DetailedStyle { get; private set; }
        public string TalentName { get; private set; }
        public string TalentDesc { get; private set; }
        public byte PrimaryR { get; private set; }
        public byte PrimaryG { get; private set; }
        public byte PrimaryB { get; private set; }
        public byte AccentR { get; private set; }
        public byte AccentG { get; private set; }
        public byte AccentB { get; private set; }
        public IReadOnlyList<string> SignatureCardIds { get; private set; }
        public IReadOnlyList<string> SpecialCardIds { get; private set; }
        public string OrdinaryEnemyTitle1 { get; private set; }
        public string OrdinaryEnemyTitle2 { get; private set; }
        public string EliteEnemyTitle { get; private set; }

        public ChampionDef(
            ChampionId id,
            string key,
            string name,
            string territoryName,
            string spriteResource,
            string shortWinPlan,
            string detailedStyle,
            string talentName,
            string talentDesc,
            byte pr, byte pg, byte pb,
            byte ar, byte ag, byte ab,
            string[] signatureCardIds,
            string[] specialCardIds,
            string ord1, string ord2, string elite)
        {
            Id = id;
            Key = key;
            Name = name;
            TerritoryName = territoryName;
            SpriteResource = spriteResource;
            ShortWinPlan = shortWinPlan;
            DetailedStyle = detailedStyle;
            TalentName = talentName;
            TalentDesc = talentDesc;
            PrimaryR = pr; PrimaryG = pg; PrimaryB = pb;
            AccentR = ar; AccentG = ag; AccentB = ab;
            SignatureCardIds = signatureCardIds;
            SpecialCardIds = specialCardIds;
            OrdinaryEnemyTitle1 = ord1;
            OrdinaryEnemyTitle2 = ord2;
            EliteEnemyTitle = elite;
        }
    }

    public sealed class RelicDef
    {
        public RelicId Id { get; private set; }
        public string Name { get; private set; }
        public string Icon { get; private set; }
        public string Description { get; private set; }

        public RelicDef(RelicId id, string name, string icon, string desc)
        {
            Id = id;
            Name = name;
            Icon = icon;
            Description = desc;
        }
    }

    public sealed class CardDef
    {
        public string Id { get; private set; }
        public string Name { get; private set; }
        public ChampionId? OwnerChampion { get; private set; } // null = Neutral
        public bool IsToken { get; private set; }
        public CardFamily Family { get; private set; }
        public CardPlayKind PlayKind { get; private set; }
        public TargetRule Targeting { get; private set; }

        public int BaseCost { get; private set; }
        public int BaseAttack { get; private set; }
        public int BaseHealth { get; private set; }

        // Innate unit keywords
        public bool HasGarde { get; private set; }
        public int DamageReduction { get; private set; }
        public int MaxAttacksPerTurn { get; private set; }
        public bool CanBypassGarde { get; private set; }
        public bool EntersWithEsquive { get; private set; }
        public bool HasTurnStartGrowth { get; private set; }
        public bool HasPoisonOnHit { get; private set; }
        public int ArrivalHeartHeal { get; private set; }
        public int EndTurnHeartHeal { get; private set; }
        public string SummonedTokenId { get; private set; }

        public string RectoResource { get; private set; }
        public string PortraitResource { get; private set; }
        public string BaseText { get; private set; }
        public string UpgradedText { get; private set; }

        public CardDef(
            string id,
            string name,
            ChampionId? ownerChampion,
            bool isToken,
            CardFamily family,
            CardPlayKind playKind,
            TargetRule targeting,
            int cost,
            int atk,
            int hp,
            bool garde,
            int dmgRed,
            int maxAttacks,
            bool bypassGarde,
            bool entersEsquive,
            bool growth,
            bool poisonOnHit,
            int arrivalHeal,
            int endTurnHeal,
            string summonedTokenId,
            string baseText,
            string upgradedText)
        {
            Id = id;
            Name = name;
            OwnerChampion = ownerChampion;
            IsToken = isToken;
            Family = family;
            PlayKind = playKind;
            Targeting = targeting;
            BaseCost = cost;
            BaseAttack = atk;
            BaseHealth = hp;
            HasGarde = garde;
            DamageReduction = dmgRed;
            MaxAttacksPerTurn = maxAttacks;
            CanBypassGarde = bypassGarde;
            EntersWithEsquive = entersEsquive;
            HasTurnStartGrowth = growth;
            HasPoisonOnHit = poisonOnHit;
            ArrivalHeartHeal = arrivalHeal;
            EndTurnHeartHeal = endTurnHeal;
            SummonedTokenId = summonedTokenId;
            // Les 40 cartes de champion utilisent le maitre PNG extrait de la planche d'origine ;
            // les 4 neutres et les jetons gardent leur visuel dedie.
            RectoResource = (ownerChampion.HasValue && !isToken) ? id + ".png" : id + ".jpg";
            PortraitResource = id + "#portrait";
            BaseText = baseText;
            UpgradedText = upgradedText;
        }

        public bool IsSpecial { get { return Family == CardFamily.Speciale; } }
        public bool IsNeutral { get { return !OwnerChampion.HasValue && !IsToken; } }

        public int GetCost(bool upgraded)
        {
            if (!upgraded) return BaseCost;
            if (PlayKind != CardPlayKind.Unit && BaseCost >= 2)
                return BaseCost - 1;
            return BaseCost;
        }

        public int GetAttack(bool upgraded)
        {
            if (!upgraded || PlayKind != CardPlayKind.Unit) return BaseAttack;
            return BaseAttack > 0 ? BaseAttack + 1 : BaseAttack;
        }

        public int GetHealth(bool upgraded)
        {
            if (!upgraded || PlayKind != CardPlayKind.Unit) return BaseHealth;
            return BaseAttack == 0 ? BaseHealth + 2 : BaseHealth;
        }

        public string GetDisplayName(bool upgraded)
        {
            return upgraded ? Name + " +" : Name;
        }

        public string GetRulesText(bool upgraded, bool campaignMode)
        {
            if (Id == "A01" && campaignMode)
            {
                return "Variante Campagne : La première carte adverse jouée au prochain tour coûte +2 ÉN (expire au premier paiement ou en fin de tour).";
            }
            return upgraded && !string.IsNullOrEmpty(UpgradedText) ? UpgradedText : BaseText;
        }

        public string FamilySymbolAndLabel
        {
            get
            {
                switch (Family)
                {
                    case CardFamily.Malus: return "☠ MALUS";
                    case CardFamily.Bonus:
                        return PlayKind == CardPlayKind.Aura ? "☀ BONUS · AURA"
                            : (PlayKind == CardPlayKind.Equipment ? "🎸 BONUS · ÉQUIPEMENT" : "✦ BONUS · SORT");
                    case CardFamily.Attaquant: return "⚔ ATTAQUE";
                    case CardFamily.Defenseur: return "🛡 DÉFENSE";
                    case CardFamily.Speciale:
                        return PlayKind == CardPlayKind.Unit ? "★ SPÉCIALE · UNITÉ" : "★ SPÉCIALE · SORT";
                    default: return "";
                }
            }
        }
    }

    public sealed class DeckCardInstance
    {
        public string InstanceUid { get; set; }
        public string DefId { get; set; }
        public bool IsUpgraded { get; set; }

        public DeckCardInstance() { }

        public DeckCardInstance(string defId, bool upgraded = false, string uid = null)
        {
            InstanceUid = string.IsNullOrEmpty(uid) ? Guid.NewGuid().ToString("N").Substring(0, 10) : uid;
            DefId = defId;
            IsUpgraded = upgraded;
        }

        public CardDef Def { get { return CardCatalog.Get(DefId); } }
        public int Cost { get { return Def.GetCost(IsUpgraded); } }
        public int BaseAtk { get { return Def.GetAttack(IsUpgraded); } }
        public int BaseHp { get { return Def.GetHealth(IsUpgraded); } }
        public string DisplayName { get { return Def.GetDisplayName(IsUpgraded); } }

        public DeckCardInstance CloneCopy()
        {
            return new DeckCardInstance(DefId, IsUpgraded, InstanceUid);
        }
    }

    public static class ChampionCatalog
    {
        public static readonly ChampionId[] CampaignCoreFour =
        {
            ChampionId.Arthur, ChampionId.Joao, ChampionId.Rami, ChampionId.Johann
        };

        public static readonly IReadOnlyList<ChampionDef> All = new List<ChampionDef>
        {
            new ChampionDef(
                ChampionId.Arthur, "arthur", "Arthur", "Cloître d'Arthur", "champ_arthur.png",
                "Contrôle le combat avec Garde, le Silence et les deux frappes de Lily.",
                "Il gagne le temps nécessaire pour faire frapper Lily. Sa faiblesse est le coût d'une main de soins quand le terrain lui échappe.",
                "Serment de pierre",
                "Une fois par tour adverse, quand une Garde alliée subit une attaque et survit avec au moins 1 PV effectivement perdu, rend 1 PV à ton Cœur.",
                216, 178, 96,   56, 204, 186,
                new[] { "A01","A02","A03","A04","A05","A06","A07","A08","A09","A10" },
                new[] { "A09","A10" },
                "Veilleur du Cloître", "Moine de Ronce", "Archiviste de Pierre"
            ),
            new ChampionDef(
                ChampionId.Joao, "joao", "Joao", "Scène de Joao", "champ_joao.png",
                "Accélère sa pose avec l'énergie, équipe ses unités et les fait grandir.",
                "Il décide quand investir dans le terrain. Un tour passé à protéger Edgeur peut valoir davantage qu'une attaque immédiate.",
                "Balance son",
                "La première fois de chaque tour où tu dépenses une énergie au-delà de ta capacité normale, donne +1 ATQ pour ce tour à l'unité alliée la plus à gauche.",
                172, 180, 196,  234, 58, 152,
                new[] { "J01","J02","J03","J04","J05","J06","J07","J08","J09","J10" },
                new[] { "J09","J10" },
                "Roadie des Amplis", "Batteur de Fonte", "Régisseur Furieux"
            ),
            new ChampionDef(
                ChampionId.Rami, "rami", "Rami", "Arcade de Rami", "champ_rami.png",
                "Contourne Garde avec le Fouet, entrave les menaces et protège ses clés par Esquive.",
                "Il décide quelle attaque adverse laisser passer. Le Fouet menace un Cœur derrière une Garde, mais tout sacrifier le laisse exposé.",
                "Un coup d'avance",
                "La première attaque ennemie esquivée de chaque tour te fait piocher une carte.",
                222, 184, 92,   34, 146, 98,
                new[] { "R01","R02","R03","R04","R05","R06","R07","R08","R09","R10" },
                new[] { "R09","R10" },
                "Surveillant du Couloir", "Bluffeur des Arcades", "Maître du Pendule"
            ),
            new ChampionDef(
                ChampionId.Johann, "johann", "Johann", "Station de Johann", "champ_johann.png",
                "Dissipe les Gardes adverses, retourne les ennemis entre eux et les ronge au Poison.",
                "Il retourne les défenses adverses contre leur propriétaire. Son meilleur tour dépend du placement ennemi et de l'instant de la dissipation.",
                "Retour de signal",
                "La première fois de ton tour où un ennemi perd réellement Garde ou reçoit Silence pour la première fois ce tour, lui inflige 1 dégât direct.",
                52, 218, 242,   184, 78, 255,
                new[] { "H01","H02","H03","H04","H05","H06","H07","H08","H09","H10" },
                new[] { "H09","H10" },
                "Drone de Relais", "Opérateur Fantôme", "Ingénieur Surchargé"
            )
        };

        private static readonly Dictionary<ChampionId, ChampionDef> ById = All.ToDictionary(c => c.Id);
        public static ChampionDef Get(ChampionId id) { return ById[id]; }
    }

    public static class RelicCatalog
    {
        public static readonly IReadOnlyList<RelicDef> All = new List<RelicDef>
        {
            new RelicDef(RelicId.EclatPoli, "Éclat poli", "💎", "Au début de chaque combat, rend 2 PV à ton Cœur."),
            new RelicDef(RelicId.TicketFroisse, "Ticket froissé", "🎟", "La première carte achetée chez chaque marchand coûte 4 pièces de moins."),
            new RelicDef(RelicId.MediatorFendu, "Médiator fendu", "⚡", "La première unité posée à ton premier tour gagne +1 ATQ pour ce tour."),
            new RelicDef(RelicId.FilDeCuivre, "Fil de cuivre", "🔌", "Ta première attaque de chaque combat qui détruit une unité te fait piocher une carte."),
            new RelicDef(RelicId.PieceTrouee, "Pièce trouée", "🪙", "Chaque victoire ordinaire ou élite rapporte 3 pièces supplémentaires."),
            new RelicDef(RelicId.BrocheDeRonce, "Broche de ronce", "🌿", "Ta première Garde posée de chaque combat obtient +2 PV max et actuels pour ce combat.")
        };

        private static readonly Dictionary<RelicId, RelicDef> ById = All.ToDictionary(r => r.Id);
        public static RelicDef Get(RelicId id) { return ById[id]; }
    }

    public static class CardCatalog
    {
        public static readonly IReadOnlyList<CardDef> AllPlayable = new List<CardDef>
        {
            // ==================== ARTHUR (A01..A10) ====================
            new CardDef("A01", "Transformation en diable", ChampionId.Arthur, false, CardFamily.Malus, CardPlayKind.ImmediateSpell, TargetRule.None,
                3, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Au prochain tour adverse, l'adversaire ne peut jouer aucune carte de sa main. Ses unités déjà posées peuvent attaquer.",
                "Coût réduit à 2 ÉN. Interdit les cartes de la main adverse au prochain tour (Campagne : +2 ÉN sur sa 1re carte)."),
            new CardDef("A02", "Propagation de la dépression", ChampionId.Arthur, false, CardFamily.Malus, CardPlayKind.ImmediateSpell, TargetRule.SingleEnemyUnit,
                1, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Une unité ennemie perd 3 ATQ jusqu'à la fin de son prochain tour (minimum 0).",
                "Une unité ennemie perd 4 ATQ jusqu'à la fin de son prochain tour (minimum 0)."),
            new CardDef("A03", "Ego", ChampionId.Arthur, false, CardFamily.Bonus, CardPlayKind.Aura, TargetRule.None,
                1, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Aura près du Cœur. Annule le prochain Malus adverse qui affecte ton camp, puis rejoint la défausse.",
                "Aura près du Cœur. Annule le prochain Malus adverse, rend 2 PV à ton Cœur, puis rejoint la défausse."),
            new CardDef("A04", "Invocation de la Gothmommy", ChampionId.Arthur, false, CardFamily.Bonus, CardPlayKind.ImmediateSpell, TargetRule.None,
                2, 0, 0, false, 0, 0, false, false, false, false, 6, 0, null,
                "Rend 6 PV à ton Cœur (maximum 35).",
                "Coût réduit à 1 ÉN. Rend 6 PV à ton Cœur (maximum 35)."),
            new CardDef("A05", "Invocation de Lily", ChampionId.Arthur, false, CardFamily.Attaquant, CardPlayKind.Unit, TargetRule.None,
                3, 4, 2, false, 0, 2, false, false, false, false, 0, 0, "LILY",
                "Invoque Lily (4 ATQ / 2 PV). Peut attaquer deux fois par tour ; recalcule les cibles après la première frappe.",
                "Invoque Lily + (5 ATQ / 2 PV). Peut attaquer deux fois par tour ; recalcule les cibles après la première frappe."),
            new CardDef("A06", "Mute", ChampionId.Arthur, false, CardFamily.Attaquant, CardPlayKind.Unit, TargetRule.UnitArrivalOptionalEnemy,
                3, 5, 3, false, 0, 1, false, false, false, false, 0, 0, null,
                "5 ATQ / 3 PV. À la pose, réduit au Silence une unité ennemie choisie si possible (ne peut pas attaquer à son prochain tour).",
                "6 ATQ / 3 PV. À la pose, réduit au Silence une unité ennemie choisie si possible."),
            new CardDef("A07", "Protection de Lily", ChampionId.Arthur, false, CardFamily.Defenseur, CardPlayKind.Unit, TargetRule.None,
                2, 2, 7, true, 0, 1, false, false, false, false, 0, 0, null,
                "2 ATQ / 7 PV. Garde dès la pose (les attaques ennemies doivent viser une Garde).",
                "3 ATQ / 7 PV. Garde dès la pose."),
            new CardDef("A08", "Bouclier démoniaque", ChampionId.Arthur, false, CardFamily.Defenseur, CardPlayKind.Unit, TargetRule.None,
                3, 1, 8, true, 2, 1, false, false, false, false, 0, 0, null,
                "1 ATQ / 8 PV. Garde. Réduit de 2 les dégâts de chaque attaque reçue (minimum 0).",
                "2 ATQ / 8 PV. Garde. Réduit de 2 les dégâts de chaque attaque reçue (minimum 0)."),
            new CardDef("A09", "Embrouille avec le daron", ChampionId.Arthur, false, CardFamily.Speciale, CardPlayKind.Unit, TargetRule.None,
                2, 2, 6, true, 0, 1, false, false, false, false, 2, 0, null,
                "2 ATQ / 6 PV. Garde. À la pose, rend 2 PV à ton Cœur.",
                "3 ATQ / 6 PV. Garde. À la pose, rend 2 PV à ton Cœur."),
            new CardDef("A10", "Plus de voiture", ChampionId.Arthur, false, CardFamily.Speciale, CardPlayKind.Unit, TargetRule.None,
                2, 0, 4, false, 0, 1, false, false, false, false, 0, 2, null,
                "0 ATQ / 4 PV. Soigneur. À la fin de chacun de tes tours, rend 2 PV à ton Cœur.",
                "0 ATQ / 6 PV. Soigneur. À la fin de chacun de tes tours, rend 2 PV à ton Cœur."),

            // ==================== JOAO (J01..J10) ====================
            new CardDef("J01", "Mission locale", ChampionId.Joao, false, CardFamily.Bonus, CardPlayKind.ImmediateSpell, TargetRule.None,
                1, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Gagne 2 énergies pour ce tour (paie 1 puis gagne 2 ; le surplus peut dépasser la capacité).",
                "Gagne 3 énergies brutes pour ce tour (paie 1 puis gagne 3 ; le surplus peut dépasser la capacité)."),
            new CardDef("J02", "Guitare du maître Joao", ChampionId.Joao, false, CardFamily.Bonus, CardPlayKind.Equipment, TargetRule.SingleAlliedUnitWithoutEquipment,
                2, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Équipe une unité alliée. Après une attaque reçue, renvoie à l'attaquant la moitié des PV effectivement perdus (arrondie à l'inférieur).",
                "Coût réduit à 1 ÉN. Équipe une unité alliée : renvoie la moitié des PV effectivement perdus sur attaque reçue."),
            new CardDef("J03", "Alcool de Joao", ChampionId.Joao, false, CardFamily.Malus, CardPlayKind.ImmediateSpell, TargetRule.TwoDistinctEnemyUnits,
                3, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Choisis deux unités ennemies. Les deux s'attaquent mutuellement.",
                "Choisis deux unités ennemies. Les deux s'attaquent mutuellement. (Coût réduit à 2 ÉN)"),
            new CardDef("J04", "Négatif sur le compte", ChampionId.Joao, false, CardFamily.Malus, CardPlayKind.ImmediateSpell, TargetRule.None,
                1, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Après la prochaine recharge adverse, retire 1 énergie disponible (minimum 0).",
                "Après la prochaine recharge adverse, retire 2 énergies disponibles (minimum 0)."),
            new CardDef("J05", "Infogeek", ChampionId.Joao, false, CardFamily.Attaquant, CardPlayKind.Unit, TargetRule.UnitArrivalInfogeekChoice,
                3, 4, 2, false, 0, 1, false, false, false, false, 0, 0, null,
                "4 ATQ / 2 PV. À la pose, choisis entre piocher une carte ou infliger 1 dégât à une unité ennemie.",
                "5 ATQ / 2 PV. À la pose, choisis entre piocher une carte ou infliger 1 dégât à une unité ennemie."),
            new CardDef("J06", "Edgeur de Joao", ChampionId.Joao, false, CardFamily.Attaquant, CardPlayKind.Unit, TargetRule.None,
                2, 3, 2, false, 0, 1, false, false, true, false, 0, 0, null,
                "3 ATQ / 2 PV. Déjà en jeu au début de ton tour, gagne définitivement +1 ATQ et +1 PV.",
                "4 ATQ / 2 PV. Déjà en jeu au début de ton tour, gagne définitivement +1 ATQ et +1 PV."),
            new CardDef("J07", "Le gros Joao", ChampionId.Joao, false, CardFamily.Defenseur, CardPlayKind.Unit, TargetRule.None,
                3, 1, 9, true, 0, 1, false, false, false, false, 0, 0, null,
                "1 ATQ / 9 PV. Garde.",
                "2 ATQ / 9 PV. Garde."),
            new CardDef("J08", "Invocation de Valentin", ChampionId.Joao, false, CardFamily.Defenseur, CardPlayKind.Unit, TargetRule.None,
                3, 2, 8, true, 0, 1, false, false, false, false, 0, 0, "VALENTIN",
                "Invoque Valentin (2 ATQ / 8 PV) avec Garde dans la case choisie.",
                "Invoque Valentin + (3 ATQ / 8 PV) avec Garde dans la case choisie."),
            new CardDef("J09", "Sèche", ChampionId.Joao, false, CardFamily.Speciale, CardPlayKind.ImmediateSpell, TargetRule.None,
                2, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Inflige simultanément 1 dégât à chaque unité ennemie. Le Cœur est épargné.",
                "Coût réduit à 1 ÉN. Inflige simultanément 1 dégât à chaque unité ennemie."),
            new CardDef("J10", "Prise de masse", ChampionId.Joao, false, CardFamily.Speciale, CardPlayKind.ImmediateSpell, TargetRule.None,
                3, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Chaque unité alliée actuellement en jeu gagne définitivement +1 ATQ et +1 PV.",
                "Coût réduit à 2 ÉN. Chaque unité alliée présente gagne définitivement +1 ATQ et +1 PV."),

            // ==================== RAMI (R01..R10) ====================
            new CardDef("R01", "Zaïbet le CPE", ChampionId.Rami, false, CardFamily.Malus, CardPlayKind.ImmediateSpell, TargetRule.SingleEnemyUnit,
                1, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Applique Entrave à une unité ennemie (perd une charge d'attaque à son prochain tour).",
                "Applique Entrave et -1 ATQ à une unité ennemie pour son prochain tour."),
            new CardDef("R02", "Ramadan", ChampionId.Rami, false, CardFamily.Malus, CardPlayKind.ImmediateSpell, TargetRule.SingleEnemyUnit,
                1, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Une unité ennemie perd 2 ATQ jusqu'à la fin de son prochain tour (minimum 0).",
                "Une unité ennemie perd 3 ATQ jusqu'à la fin de son prochain tour (minimum 0)."),
            new CardDef("R03", "Spider-Noir", ChampionId.Rami, false, CardFamily.Bonus, CardPlayKind.ImmediateSpell, TargetRule.None,
                1, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Pioche une carte.",
                "Pioche une carte, puis regarde les 2 cartes du dessus de ta pioche et permute-les si tu le souhaites."),
            new CardDef("R04", "Quitter le cours de Bouckaert en scred", ChampionId.Rami, false, CardFamily.Bonus, CardPlayKind.ImmediateSpell, TargetRule.SingleAlliedUnit,
                1, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Une unité alliée gagne +2 ATQ jusqu'à la fin de ce tour.",
                "Une unité alliée gagne +3 ATQ jusqu'à la fin de ce tour."),
            new CardDef("R05", "Fouet du cowboy", ChampionId.Rami, false, CardFamily.Attaquant, CardPlayKind.Unit, TargetRule.None,
                3, 4, 3, false, 0, 1, true, false, false, false, 0, 0, null,
                "4 ATQ / 3 PV. Peut attaquer une unité ou le Cœur adverse à travers Garde.",
                "5 ATQ / 3 PV. Peut attaquer une unité ou le Cœur adverse à travers Garde."),
            new CardDef("R06", "Parler en arabe", ChampionId.Rami, false, CardFamily.Attaquant, CardPlayKind.Unit, TargetRule.UnitArrivalOptionalOtherAlly,
                2, 3, 4, false, 0, 1, false, false, false, false, 0, 0, null,
                "3 ATQ / 4 PV. À l'arrivée, donne définitivement +1 ATQ à un autre allié présent.",
                "4 ATQ / 4 PV. À l'arrivée, donne définitivement +1 ATQ à un autre allié présent."),
            new CardDef("R07", "Mensonge", ChampionId.Rami, false, CardFamily.Defenseur, CardPlayKind.Unit, TargetRule.None,
                2, 2, 5, false, 0, 1, false, true, false, false, 0, 0, null,
                "2 ATQ / 5 PV. Entre en jeu avec Esquive (absorbe la prochaine attaque reçue).",
                "3 ATQ / 5 PV. Entre en jeu avec Esquive (absorbe la prochaine attaque reçue)."),
            new CardDef("R08", "Blocus", ChampionId.Rami, false, CardFamily.Defenseur, CardPlayKind.Unit, TargetRule.None,
                2, 1, 7, true, 0, 1, false, false, false, false, 0, 0, null,
                "1 ATQ / 7 PV. Garde.",
                "2 ATQ / 7 PV. Garde."),
            new CardDef("R09", "Bangfumeur", ChampionId.Rami, false, CardFamily.Speciale, CardPlayKind.ImmediateSpell, TargetRule.SingleAlliedUnitWithoutEsquive,
                1, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Donne Esquive à une unité alliée qui n'en possède pas.",
                "Donne Esquive et rend 2 PV à une unité alliée sans Esquive."),
            new CardDef("R10", "Guitare foudroyante", ChampionId.Rami, false, CardFamily.Speciale, CardPlayKind.ImmediateSpell, TargetRule.OneOrTwoDistinctEnemyUnits,
                2, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Inflige 2 dégâts à deux unités ennemies distinctes (ou 2 dégâts à l'unique cible ennemie).",
                "Coût réduit à 1 ÉN. Inflige 2 dégâts à deux unités ennemies distinctes (ou à l'unique cible)."),

            // ==================== JOHANN (H01..H10) ====================
            new CardDef("H01", "Allez, ferme ta gueule !", ChampionId.Johann, false, CardFamily.Malus, CardPlayKind.ImmediateSpell, TargetRule.None,
                3, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Dissipe tous les attributs positifs, bonus et équipements des unités ennemies présentes (y compris Garde).",
                "Coût réduit à 2 ÉN. Dissipe tous les attributs positifs, bonus et équipements des unités ennemies."),
            new CardDef("H02", "Dardevil Johann", ChampionId.Johann, false, CardFamily.Malus, CardPlayKind.ImmediateSpell, TargetRule.SingleEnemyUnit,
                1, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Réduit une unité ennemie au Silence jusqu'à la fin de son prochain tour.",
                "Réduit une unité ennemie au Silence et lui inflige 1 dégât direct."),
            new CardDef("H03", "Johann Silverhand", ChampionId.Johann, false, CardFamily.Bonus, CardPlayKind.ImmediateSpell, TargetRule.SingleEnemyUnit,
                2, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Inflige 2 dégâts à une unité ennemie et aux unités ennemies dans ses cases adjacentes.",
                "Coût réduit à 1 ÉN. Inflige 2 dégâts à une unité ennemie et à ses voisines adjacentes."),
            new CardDef("H04", "Tu n'es pas le chef", ChampionId.Johann, false, CardFamily.Bonus, CardPlayKind.ImmediateSpell, TargetRule.SingleAlliedUnit,
                1, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Une unité alliée gagne définitivement +3 PV actuels et maximum.",
                "Une unité alliée gagne définitivement +4 PV actuels et maximum."),
            new CardDef("H05", "Yohann", ChampionId.Johann, false, CardFamily.Attaquant, CardPlayKind.Unit, TargetRule.UnitArrivalOptionalTwoEnemies,
                3, 4, 3, false, 0, 1, false, false, false, false, 0, 0, null,
                "4 ATQ / 3 PV. À la pose, choisis un ennemi qui frappe immédiatement un autre ennemi (si au moins 2 ennemis).",
                "5 ATQ / 3 PV. À la pose, choisis un ennemi qui frappe immédiatement un autre ennemi."),
            new CardDef("H06", "Glucide Johann", ChampionId.Johann, false, CardFamily.Attaquant, CardPlayKind.Unit, TargetRule.None,
                3, 5, 3, false, 0, 1, false, false, false, true, 0, 0, null,
                "5 ATQ / 3 PV. Après avoir fait perdre des PV à une unité par une frappe, lui applique Poison (1 dégât × 2 fins de tour).",
                "6 ATQ / 3 PV. Applique Poison aux unités blessées par ses frappes."),
            new CardDef("H07", "Mistigri", ChampionId.Johann, false, CardFamily.Defenseur, CardPlayKind.Unit, TargetRule.None,
                2, 2, 7, true, 0, 1, false, false, false, false, 0, 0, null,
                "2 ATQ / 7 PV. Garde.",
                "3 ATQ / 7 PV. Garde."),
            new CardDef("H08", "Fou Johann", ChampionId.Johann, false, CardFamily.Defenseur, CardPlayKind.Unit, TargetRule.None,
                2, 0, 10, true, 0, 1, false, false, false, false, 0, 0, null,
                "0 ATQ / 10 PV. Garde. Peut attaquer si son ATQ devient positive.",
                "0 ATQ / 12 PV. Garde. Peut attaquer si son ATQ devient positive."),
            new CardDef("H09", "Mec en sourdine", ChampionId.Johann, false, CardFamily.Speciale, CardPlayKind.ImmediateSpell, TargetRule.SingleAlliedUnit,
                2, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Rend 2 PV à une unité alliée et lui donne définitivement +2 ATQ.",
                "Coût réduit à 1 ÉN. Rend 2 PV à une unité alliée et lui donne définitivement +2 ATQ."),
            new CardDef("H10", "Fiat Panda", ChampionId.Johann, false, CardFamily.Speciale, CardPlayKind.ImmediateSpell, TargetRule.SingleAlliedUnitWithoutEsquive,
                1, 0, 0, false, 0, 0, false, false, false, false, 0, 0, null,
                "Donne Esquive à une unité alliée qui n'en possède pas.",
                "Donne Esquive et rend 2 PV à une unité alliée sans Esquive."),

            // ==================== NEUTRALS (N01..N04) ====================
            new CardDef("N01", "Mercenaire des Ruines", null, false, CardFamily.Attaquant, CardPlayKind.Unit, TargetRule.None,
                1, 2, 2, false, 0, 1, false, false, false, false, 0, 0, null,
                "2 ATQ / 2 PV. Éclaireur rapide sans attribut particulier.",
                "3 ATQ / 2 PV. Éclaireur rapide."),
            new CardDef("N02", "Sentinelle de Ronce", null, false, CardFamily.Defenseur, CardPlayKind.Unit, TargetRule.None,
                1, 1, 4, true, 0, 1, false, false, false, false, 0, 0, null,
                "1 ATQ / 4 PV. Garde.",
                "2 ATQ / 4 PV. Garde."),
            new CardDef("N03", "Chevalier du Crépuscule", null, false, CardFamily.Attaquant, CardPlayKind.Unit, TargetRule.None,
                4, 4, 5, false, 0, 1, false, false, false, false, 0, 0, null,
                "4 ATQ / 5 PV. Combattant lourd sans attribut particulier.",
                "5 ATQ / 5 PV. Combattant lourd."),
            new CardDef("N04", "Calice de Cendre", null, false, CardFamily.Bonus, CardPlayKind.ImmediateSpell, TargetRule.None,
                1, 0, 0, false, 0, 0, false, false, false, false, 3, 0, null,
                "Rend 3 PV à ton Cœur (maximum 35).",
                "Rend 5 PV à ton Cœur (maximum 35).")
        };

        public static readonly CardDef LilyToken = new CardDef(
            "LILY", "Lily", ChampionId.Arthur, true, CardFamily.Attaquant, CardPlayKind.Unit, TargetRule.None,
            3, 4, 2, false, 0, 2, false, false, false, false, 0, 0, null,
            "Invoquée par Arthur · Peut attaquer deux fois par tour en recalculant les cibles après la première frappe.",
            "Invoquée par Arthur · 5 ATQ / 2 PV · Peut attaquer deux fois par tour.");

        public static readonly CardDef ValentinToken = new CardDef(
            "VALENTIN", "Valentin", ChampionId.Joao, true, CardFamily.Defenseur, CardPlayKind.Unit, TargetRule.None,
            3, 2, 8, true, 0, 1, false, false, false, false, 0, 0, null,
            "Invoqué par Joao · Défenseur avec Garde.",
            "Invoqué par Joao · 3 ATQ / 8 PV · Défenseur avec Garde.");

        private static readonly Dictionary<string, CardDef> ById = BuildMap();

        private static Dictionary<string, CardDef> BuildMap()
        {
            Dictionary<string, CardDef> map = new Dictionary<string, CardDef>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < AllPlayable.Count; i++)
                map[AllPlayable[i].Id] = AllPlayable[i];
            map[LilyToken.Id] = LilyToken;
            map[ValentinToken.Id] = ValentinToken;
            return map;
        }

        public static CardDef Get(string id)
        {
            CardDef d;
            if (ById.TryGetValue(id, out d)) return d;
            throw new ArgumentException("Unknown CardDef Id: " + id);
        }

        public static bool Exists(string id)
        {
            return !string.IsNullOrEmpty(id) && ById.ContainsKey(id);
        }

        public static IEnumerable<CardDef> GetChampionCards(ChampionId champ)
        {
            return ChampionCatalog.Get(champ).SignatureCardIds.Select(Get);
        }

        public static IEnumerable<CardDef> GetChampionOrdinaries(ChampionId champ)
        {
            return GetChampionCards(champ).Where(c => !c.IsSpecial);
        }

        public static IEnumerable<CardDef> GetNeutrals()
        {
            return AllPlayable.Where(c => c.IsNeutral);
        }
    }

    public static class DeckPresets
    {
        public const int ConstructedSize = 20;
        public const int CampaignMinSize = 8;
        public const int CampaignMaxSize = 20;

        public static List<DeckCardInstance> BuildQuickDuel10(ChampionId champ)
        {
            return ChampionCatalog.Get(champ).SignatureCardIds
                .Select(id => new DeckCardInstance(id, false))
                .ToList();
        }

        /// <summary>
        /// Preset 1 (Reproducible specification rule):
        /// 10 signatures + 2nd copy of the champion's 4 ordinary units + 3 pairs of neutrals (N01x2, N02x2, N03x2) = 20 cards!
        /// </summary>
        public static Dictionary<string, int> CreatePreset1SignaturePlus(ChampionId champ)
        {
            Dictionary<string, int> d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (CardDef c in CardCatalog.GetChampionCards(champ))
                d[c.Id] = 1;

            foreach (CardDef u in CardCatalog.GetChampionOrdinaries(champ).Where(c => c.PlayKind == CardPlayKind.Unit).Take(4))
                d[u.Id] = 2;

            d["N01"] = 2;
            d["N02"] = 2;
            d["N03"] = 2;
            return d;
        }

        /// <summary>Preset 2: Tempo / Offensive curve (20 cards).</summary>
        public static Dictionary<string, int> CreatePreset2Offensive(ChampionId champ)
        {
            Dictionary<string, int> d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            ChampionDef cd = ChampionCatalog.Get(champ);
            foreach (string sp in cd.SpecialCardIds) d[sp] = 1;

            List<CardDef> ords = CardCatalog.GetChampionOrdinaries(champ).ToList();
            // Double attackers and low-cost spells/malus first
            foreach (CardDef c in ords.Where(x => x.Family == CardFamily.Attaquant || x.BaseCost <= 2))
            {
                if (d.Values.Sum() + 2 <= 16) d[c.Id] = 2;
            }
            d["N01"] = 2;
            d["N03"] = 2;
            foreach (CardDef c in ords)
            {
                while (d.Values.Sum() < 20)
                {
                    int cur = d.ContainsKey(c.Id) ? d[c.Id] : 0;
                    if (cur < 2) d[c.Id] = cur + 1;
                    else break;
                }
            }
            return d;
        }

        /// <summary>Preset 3: Bastion / Control curve (20 cards).</summary>
        public static Dictionary<string, int> CreatePreset3Bastion(ChampionId champ)
        {
            Dictionary<string, int> d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            ChampionDef cd = ChampionCatalog.Get(champ);
            foreach (string sp in cd.SpecialCardIds) d[sp] = 1;

            List<CardDef> ords = CardCatalog.GetChampionOrdinaries(champ).ToList();
            foreach (CardDef c in ords.Where(x => x.Family == CardFamily.Defenseur || x.Family == CardFamily.Bonus))
            {
                if (d.Values.Sum() + 2 <= 16) d[c.Id] = 2;
            }
            d["N02"] = 2;
            d["N04"] = 2;
            foreach (CardDef c in ords)
            {
                while (d.Values.Sum() < 20)
                {
                    int cur = d.ContainsKey(c.Id) ? d[c.Id] : 0;
                    if (cur < 2) d[c.Id] = cur + 1;
                    else break;
                }
            }
            return d;
        }

        public static bool ValidateConstructedDeck(ChampionId champ, Dictionary<string, int> counts, out string error)
        {
            error = "";
            if (counts == null) { error = "Deck vide."; return false; }

            ChampionDef cd = ChampionCatalog.Get(champ);
            int total = 0;

            foreach (KeyValuePair<string, int> kv in counts)
            {
                if (kv.Value <= 0) continue;
                if (!CardCatalog.Exists(kv.Key))
                {
                    error = "Carte inconnue : " + kv.Key;
                    return false;
                }
                CardDef card = CardCatalog.Get(kv.Key);
                if (card.IsToken)
                {
                    error = "Le jeton « " + card.Name + " » ne peut pas être inclus directement.";
                    return false;
                }
                if (card.OwnerChampion.HasValue && card.OwnerChampion.Value != champ)
                {
                    error = "« " + card.Name + " » appartient à un autre champion.";
                    return false;
                }
                int max = card.IsSpecial ? 1 : 2;
                if (kv.Value > max)
                {
                    error = "Limite atteinte pour « " + card.Name + " » (maximum " + max + ").";
                    return false;
                }
                total += kv.Value;
            }

            foreach (string spId in cd.SpecialCardIds)
            {
                int c;
                if (!counts.TryGetValue(spId, out c) || c != 1)
                {
                    error = "La carte Spéciale « " + CardCatalog.Get(spId).Name + " » est obligatoire en 1 exemplaire.";
                    return false;
                }
            }

            if (total != ConstructedSize)
            {
                error = "Le deck construit doit compter exactement 20 cartes (actuellement " + total + ").";
                return false;
            }

            return true;
        }

        public static List<DeckCardInstance> ExpandConstructed(Dictionary<string, int> counts)
        {
            List<DeckCardInstance> list = new List<DeckCardInstance>();
            foreach (CardDef def in CardCatalog.AllPlayable)
            {
                int n;
                if (counts.TryGetValue(def.Id, out n) && n > 0)
                {
                    for (int i = 0; i < n; i++)
                        list.Add(new DeckCardInstance(def.Id, false));
                }
            }
            return list;
        }

        public static bool ValidateCampaignDeck(ChampionId champ, List<DeckCardInstance> cards, out string error)
        {
            error = "";
            if (cards == null || cards.Count < CampaignMinSize || cards.Count > CampaignMaxSize)
            {
                error = "Un deck de campagne doit contenir entre 8 et 20 cartes.";
                return false;
            }

            ChampionDef cd = ChampionCatalog.Get(champ);
            foreach (string spId in cd.SpecialCardIds)
            {
                int cnt = cards.Count(c => string.Equals(c.DefId, spId, StringComparison.OrdinalIgnoreCase));
                if (cnt != 1)
                {
                    error = "La Spéciale de départ « " + CardCatalog.Get(spId).Name + " » doit rester en 1 exemplaire.";
                    return false;
                }
            }

            foreach (IGrouping<string, DeckCardInstance> grp in cards.GroupBy(c => c.DefId.ToUpperInvariant()))
            {
                CardDef def = CardCatalog.Get(grp.Key);
                int max = def.IsSpecial ? 1 : 2;
                if (grp.Count() > max)
                {
                    error = "Limite dépassée pour « " + def.Name + " » (" + grp.Count() + "/" + max + ").";
                    return false;
                }
            }

            return true;
        }
    }
}
