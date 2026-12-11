using ArthurCoeurDePierre;
using UnityEngine;

namespace CoeurDePierre.Presentation
{
    /// <summary>Ce que CardFx a besoin de savoir du plateau : où sont les Cœurs et les cases.</summary>
    public interface IBoardPositions
    {
        Vector2 HeartPos(CampId camp);
        Vector2 SlotPos(CampId camp, int slot);
        float RowY(CampId camp);
    }

    /// <summary>
    /// La mise en scène propre à chaque carte.
    /// Cast : au moment où le sort est lancé. Target : sur chaque cible touchée par ce sort.
    /// Summon : quand une unité marquante arrive sur le plateau.
    /// Chaque méthode renvoie le temps à laisser à l'effet avant la suite (0 = carte sans effet dédié).
    /// Pour donner un effet à une nouvelle carte, ajoutez un « case » avec son identifiant.
    /// </summary>
    public class CardFx
    {
        readonly Fx fx;
        readonly IBoardPositions board;

        // couleurs d'ambiance par univers
        static readonly Color Gold = new Color(1f, 0.82f, 0.35f);
        static readonly Color Hellfire = new Color(1f, 0.3f, 0.12f);
        static readonly Color Violet = new Color(0.62f, 0.32f, 0.95f);
        static readonly Color Rose = new Color(0.95f, 0.45f, 0.65f);
        static readonly Color Heal = new Color(0.5f, 1f, 0.6f);
        static readonly Color Turquoise = new Color(0.3f, 0.95f, 0.9f);
        static readonly Color Magenta = new Color(0.95f, 0.25f, 0.65f);
        static readonly Color Amber = new Color(1f, 0.7f, 0.2f);
        static readonly Color Energy = new Color(0.4f, 0.8f, 1f);
        static readonly Color Smoke = new Color(0.75f, 0.75f, 0.78f, 0.55f);
        static readonly Color Cyan = new Color(0.2f, 0.9f, 1f);
        static readonly Color Moon = new Color(0.55f, 0.6f, 1f);
        static readonly Color Chain = new Color(0.75f, 0.78f, 0.85f);

        public CardFx(Fx fx, IBoardPositions board)
        {
            this.fx = fx;
            this.board = board;
        }

        static CampId Other(CampId c) { return c == CampId.Player ? CampId.Bot : CampId.Player; }

        Vector2 RowCenter(CampId camp) { return new Vector2(0f, board.RowY(camp)); }

        // ------------------------------------------------------------------ lancement du sort

        public float Cast(CardDef card, CampId actor)
        {
            if (card == null) return 0f;
            Vector2 me = board.HeartPos(actor), foe = board.HeartPos(Other(actor));
            switch (card.Id)
            {
                case "A01": // Transformation en diable : l'enfer s'ouvre sous l'adversaire
                    fx.Flash(new Color(0.8f, 0.05f, 0.02f, 0.45f), 0.5f);
                    fx.MagicCircle(foe, Hellfire, 300f, 1.2f);
                    fx.Rising(foe, Hellfire, 30, 140f, 1.3f);
                    fx.Shake(14f, 0.45f);
                    AudioManager.Play("SeismicWave");
                    return 0.9f;

                case "A02": // Propagation de la dépression : un cercle violet se forme chez le lanceur
                    fx.MagicCircle(me, Violet, 200f, 0.8f);
                    AudioManager.Play("SmokeSwirl");
                    return 0.35f;

                case "A03": // Ego : un dôme doré protège le Cœur
                    fx.Dome(me, Gold, 300f, false, 1.1f);
                    fx.Rising(me, Gold, 14, 100f);
                    AudioManager.Play("Buff");
                    return 0.7f;

                case "A04": // Gothmommy : pluie de pétales sombres sur le Cœur
                    fx.Petals(me, Rose, 26, 300f);
                    fx.Petals(me, new Color(0.35f, 0.1f, 0.25f), 12, 300f);
                    fx.Glow(me, Rose, 320f, 1f);
                    return 0.7f;

                case "N04": // Calice de Cendre : braises et cendres qui montent
                    fx.Shockwave(me, Amber, 40f, 260f, 0.6f);
                    fx.Rising(me, new Color(1f, 0.55f, 0.2f), 18, 80f);
                    fx.Rising(me, new Color(0.5f, 0.45f, 0.45f, 0.7f), 12, 120f);
                    return 0.5f;

                case "J01": // Mission locale : l'énergie afflue
                    for (int i = 0; i < 4; i++) fx.Bolt(me + new Vector2(Random.Range(-260f, 260f), -320f), me, Energy, 0.3f + i * 0.08f, 40f);
                    fx.Shockwave(me, Energy, 60f, 260f, 0.5f);
                    AudioManager.Play("Upgrade");
                    return 0.55f;

                case "J02": // Guitare du maître Joao : accord saturé
                    fx.Shockwave(me, Magenta, 40f, 300f, 0.5f);
                    AudioManager.Play("SigJoao");
                    return 0.3f;

                case "J03": // Alcool de Joao : bulles ambrées
                    fx.Rising(RowCenter(Other(actor)), Amber, 30, 420f, 1.2f);
                    AudioManager.Play("SmokeSwirl");
                    return 0.4f;

                case "J04": // Négatif sur le compte : l'énergie adverse fuit
                    for (int i = 0; i < 5; i++) fx.Bolt(foe, foe + new Vector2(Random.Range(-220f, 220f), -260f), new Color(1f, 0.3f, 0.3f), 0.45f, 34f);
                    fx.Glow(foe, new Color(1f, 0.2f, 0.2f, 0.6f), 260f, 0.6f);
                    AudioManager.Play("Refuse");
                    return 0.55f;

                case "J09": // Sèche : un nuage de fumée balaie la rangée ennemie
                {
                    Vector2 row = RowCenter(Other(actor));
                    fx.Streaks(row + new Vector2(-600f, 0f), row + new Vector2(600f, 0f), Smoke, 14, 0.6f);
                    for (int i = -2; i <= 2; i++) fx.Fog(row + new Vector2(i * 205f, 0f), Smoke, 3, 120f, 1f);
                    AudioManager.Play("SmokeSwirl");
                    return 0.5f;
                }

                case "J10": // Prise de masse : onde dorée sur sa propre rangée
                    fx.Shockwave(RowCenter(actor), Gold, 100f, 1100f, 0.6f);
                    fx.Shake(8f, 0.3f);
                    AudioManager.Play("SeismicWave");
                    return 0.4f;

                case "R03": // Spider-Noir : une toile se tisse
                    fx.Web(me, new Color(0.85f, 0.85f, 0.9f, 0.9f), 170f, 1.1f);
                    AudioManager.Play("WhipCrack");
                    return 0.6f;

                case "R10": // Guitare foudroyante : la foudre se charge
                    fx.Glow(me, Cyan, 300f, 0.5f);
                    fx.Shockwave(me, Cyan, 40f, 240f, 0.4f);
                    AudioManager.Play("ElectricArc");
                    return 0.25f;

                case "H01": // Allez, ferme ta gueule ! : onde de choc qui coupe tout chez l'ennemi
                {
                    Vector2 row = RowCenter(Other(actor));
                    fx.Shockwave(me, Cyan, 80f, 1500f, 0.7f);
                    fx.Glitch(row, new Vector2(1100f, 240f), 0.6f);
                    fx.Shake(12f, 0.4f);
                    AudioManager.Play("Dispel", 1.2f);
                    return 0.6f;
                }

                case "H03": // Johann Silverhand : le bras chromé se charge
                case "H02": // Dardevil Johann
                    fx.Glitch(me, new Vector2(300f, 200f), 0.35f);
                    return 0.2f;

                case "H10": // Fiat Panda : la voiture déboule
                    fx.Streaks(new Vector2(-1100f, board.RowY(actor)), new Vector2(1100f, board.RowY(actor)), new Color(1f, 1f, 1f, 0.8f), 16, 0.45f);
                    AudioManager.Play("PandaSkid");
                    return 0.35f;

                default:
                    return 0f;
            }
        }

        // ------------------------------------------------------------------ sur chaque cible du sort

        public float Target(CardDef card, GameEvent e, CampId actor)
        {
            if (card == null || e.TargetSlot < 0) return 0f;
            Vector2 at = board.SlotPos(e.TargetCamp, e.TargetSlot);
            Vector2 me = board.HeartPos(actor);
            switch (card.Id)
            {
                case "A02": // brume violette qui ronge la cible
                    fx.Bolt(me, at, Violet, 0.35f);
                    fx.Fog(at, new Color(0.45f, 0.2f, 0.7f, 0.6f), 6, 130f, 1.2f);
                    return 0.45f;

                case "A06": // Mute : un anneau de silence se referme
                case "H09": // Mec en sourdine
                    fx.Shockwave(at, Violet, 260f, 60f, 0.5f);
                    fx.Shockwave(at, Violet, 200f, 40f, 0.6f);
                    return 0.35f;

                case "J02": // la guitare s'accroche : ondes sonores
                    for (int i = 0; i < 3; i++) fx.Shockwave(at, Magenta, 40f + i * 30f, 220f + i * 50f, 0.45f + i * 0.12f);
                    fx.Rising(at, Magenta, 10, 60f);
                    return 0.4f;

                case "J03": // Alcool : éclaboussure ambrée
                    fx.Particles(at, Amber, 18, 380f, 0.7f);
                    fx.Fog(at, new Color(1f, 0.65f, 0.2f, 0.4f), 3, 90f, 0.8f);
                    return 0.25f;

                case "J09": // Sèche : chaque unité tousse
                    fx.Particles(at, new Color(1f, 0.55f, 0.25f), 10, 220f, 0.5f);
                    return 0.12f;

                case "J10": // Prise de masse : chaque allié gonfle
                    fx.Rising(at, Gold, 10, 60f, 0.9f);
                    fx.Shockwave(at, Gold, 40f, 220f, 0.45f);
                    return 0.12f;

                case "R01": // Zaïbet le CPE : des chaînes se resserrent
                    fx.Shockwave(at, Chain, 300f, 120f, 0.5f);
                    fx.Shards(at, Chain, 8, 60f);
                    AudioManager.Play("WhipCrack");
                    return 0.4f;

                case "R02": // Ramadan : un voile de lune affaiblit la cible
                    fx.Glow(at + new Vector2(0f, 120f), Moon, 140f, 1f);
                    fx.Fog(at, new Color(0.35f, 0.4f, 0.8f, 0.5f), 5, 110f, 1.1f);
                    return 0.45f;

                case "R04": // Quitter le cours en scred : élan de vitesse
                    fx.Streaks(at + new Vector2(-260f, 0f), at + new Vector2(120f, 0f), new Color(0.6f, 1f, 0.6f, 0.9f), 10, 0.35f);
                    fx.Rising(at, Heal, 10, 50f);
                    return 0.3f;

                case "R09": // Bangfumeur : nuage de fumée, l'unité devient insaisissable
                case "H10": // Fiat Panda : la voiture repart dans un nuage
                    fx.Fog(at, Smoke, 8, 150f, 1.2f);
                    AudioManager.Play("Dodge");
                    return 0.45f;

                case "R10": // Guitare foudroyante : la foudre frappe chaque cible
                    fx.Lightning(me, at, Cyan, 0.4f);
                    fx.Shockwave(at, Cyan, 30f, 200f, 0.35f);
                    return 0.3f;

                case "H02": // Dardevil : glitch rouge, la cible est coupée
                    fx.Glitch(at, new Vector2(220f, 220f), 0.45f);
                    fx.Shockwave(at, new Color(1f, 0.25f, 0.25f), 240f, 50f, 0.45f);
                    return 0.35f;

                case "H03": // Johann Silverhand : décharge chromée sur la cible et ses voisines
                    fx.Lightning(me, at, Cyan, 0.4f, 7f);
                    fx.Glitch(at, new Vector2(200f, 200f), 0.35f);
                    fx.Shockwave(at, Cyan, 40f, 260f, 0.4f);
                    return 0.3f;

                case "H01": // Allez, ferme ta gueule ! : chaque ennemi perd ses protections
                    fx.Glitch(at, new Vector2(200f, 220f), 0.35f);
                    fx.Shards(at, Gold, 10, 70f);
                    return 0.15f;

                case "H04": // Tu n'es pas le chef : l'allié prend de l'ampleur
                    fx.Shockwave(at, Heal, 40f, 260f, 0.5f);
                    fx.Rising(at, Heal, 16, 60f);
                    return 0.35f;

                default:
                    return 0f;
            }
        }

        // ------------------------------------------------------------------ arrivée d'une unité

        public float Summon(CardDef card, CampId camp, int slot)
        {
            if (card == null) return 0f;
            Vector2 at = board.SlotPos(camp, slot);
            switch (card.Id)
            {
                case "LILY": // Invocation de Lily : éclair, cercle magique et flash turquoise
                    fx.Flash(new Color(0.3f, 1f, 0.95f, 0.3f), 0.35f);
                    fx.MagicCircle(at, Turquoise, 260f, 1f);
                    fx.Lightning(at + new Vector2(Random.Range(-60f, 60f), 520f), at, Turquoise, 0.35f, 7f);
                    AudioManager.Play("ElectricArc");
                    return 0.4f;

                case "A08": // Bouclier démoniaque : dôme d'armure orange
                    fx.Dome(at, new Color(1f, 0.5f, 0.15f), 280f, false, 1f);
                    AudioManager.Play("ImpactGuard");
                    return 0.4f;

                case "A09": // Embrouille avec le daron : coup de tonnerre
                    fx.Lightning(at + new Vector2(0f, 560f), at, new Color(1f, 0.95f, 0.6f), 0.4f, 8f);
                    fx.Flash(new Color(1f, 1f, 0.85f, 0.35f), 0.25f);
                    fx.Shake(10f, 0.3f);
                    AudioManager.Play("ElectricArc");
                    return 0.4f;

                case "A10": // Plus de voiture : rayon de soin vers le Cœur
                    fx.Beam(at, board.HeartPos(camp), Heal, 0.7f);
                    fx.Rising(board.HeartPos(camp), Heal, 12, 80f);
                    return 0.45f;

                case "N03": // Chevalier du Crépuscule : onde de feu et forte secousse
                    fx.Shockwave(at, Hellfire, 60f, 700f, 0.6f);
                    fx.Particles(at, new Color(1f, 0.5f, 0.15f), 30, 600f, 0.7f);
                    fx.Shake(20f, 0.45f);
                    AudioManager.Play("SeismicWave");
                    return 0.45f;

                case "VALENTIN": // Invocation de Valentin : cercle d'appel bleu
                    fx.MagicCircle(at, new Color(0.45f, 0.65f, 1f), 260f, 0.9f);
                    return 0.3f;

                case "R05": // Fouet du cowboy
                    fx.Streaks(at + new Vector2(-200f, 60f), at + new Vector2(150f, -20f), new Color(0.9f, 0.75f, 0.5f), 6, 0.25f);
                    AudioManager.Play("WhipCrack");
                    return 0.2f;

                default:
                    if (card.HasGarde) // toute Garde arrive avec un anneau doré
                    {
                        fx.Shockwave(at, Gold, 60f, 300f, 0.5f);
                        AudioManager.Play("ImpactGuard", 0.8f);
                        return 0.15f;
                    }
                    return 0f;
            }
        }
    }
}
