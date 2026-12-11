using ArthurCoeurDePierre;
using CoeurDePierre.Presentation.Art;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation
{
    /// <summary>
    /// Le Cœur de pierre d'un camp : le champion sur son estrade, son éclat de Cœur (PV) fissuré à sa couleur,
    /// ses cristaux d'énergie. Le Cœur bat plus vite et rougit quand il faiblit.
    /// </summary>
    public class HeartView : MonoBehaviour, IPointerClickHandler
    {
        const int MaxCrystals = 10;

        public CampId Camp { get; private set; }
        public Vector2 Home { get; private set; }
        public Motion Motion { get; private set; }

        BattleController battle;
        Image heart, heartGlow, highlight, champion;
        Text hpText, nameText, energyText;
        readonly Image[] crystals = new Image[MaxCrystals];
        Color energyColor = new Color(0.45f, 0.8f, 1f);
        int hp = 35, max = 35;
        float beat;

        public static HeartView Create(BattleController battle, Transform parent, CampId camp, Vector2 pos, string champ, string displayName,
                                       BoardTheme board, BoardTheme own)
        {
            var rt = Ui.Rect(camp == CampId.Player ? "Cœur joueur" : "Cœur adverse", parent, new Vector2(230f, 230f), pos);
            var v = rt.gameObject.AddComponent<HeartView>();
            v.battle = battle;
            v.Camp = camp;
            v.Home = pos;
            v.highlight = Ui.Image("Surbrillance", rt, new Vector2(340f, 340f), Vector2.zero, new Color(1f, 0.3f, 0.2f, 0f), Ui.SoftCircle);
            Kit.Glow("Aura", rt, new Vector2(300f, 300f), new Vector2(0f, 10f), Kit.WithAlpha(own.Primary, 0.22f));
            v.champion = Ui.Image("Champion", rt, new Vector2(210f, 210f), new Vector2(0f, 10f), Color.white,
                                  Ui.Load("Champions/champ_" + champ), raycast: true);
            v.champion.preserveAspect = true;

            // l'éclat de Cœur de ce champion : sa fissure brille de sa couleur
            v.heartGlow = Kit.Glow("Lueur du Cœur", rt, new Vector2(170f, 170f), new Vector2(0f, -78f), Kit.WithAlpha(own.Primary, 0.4f));
            v.heart = Ui.Image("Cœur", rt, new Vector2(104f, 104f), new Vector2(0f, -80f), Color.white, Kit.HeartEmblem(new[] { own.Primary, own.Accent }, 256));
            v.hpText = Kit.Text("PV", rt, new Vector2(110f, 50f), new Vector2(0f, -78f), board.NumberFace, 34, Color.white);
            var outline = v.hpText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);

            var plate = Kit.Sliced("Plaque du nom", rt, new Vector2(230f, 34f), new Vector2(0f, -140f), Kit.Plaque(new Color(0.08f, 0.08f, 0.1f)), Color.white);
            v.nameText = Kit.Text("Nom", plate.transform, new Vector2(226f, 30f), new Vector2(0f, 1f), Kit.Face.Heading, 17, board.Ink);
            v.nameText.text = displayName;

            // cristaux d'énergie au-dessus du champion
            for (int i = 0; i < MaxCrystals; i++)
            {
                v.crystals[i] = Ui.Image("Cristal", rt, new Vector2(18f, 18f), new Vector2(128f, -50f + i * 19f), Color.white, Kit.Diamond);
            }
            v.energyText = Kit.Text("Énergie", rt, new Vector2(80f, 26f), new Vector2(128f, -76f), board.NumberFace, 17, v.energyColor);

            v.Motion = rt.gameObject.AddComponent<Motion>();
            v.Motion.tiltFromVelocity = 0f;
            v.Motion.Teleport(pos);
            return v;
        }

        public void SetHp(int value, int maxHp)
        {
            hp = value; max = Mathf.Max(1, maxHp);
            hpText.text = value.ToString();
            float t = Mathf.InverseLerp(max * 0.6f, 0f, value);
            heart.color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.4f), t);
            hpText.color = Color.Lerp(Color.white, new Color(1f, 0.7f, 0.6f), t);
        }

        public void SetEnergy(int energy, int maxEnergy)
        {
            // colonne de cristaux à droite du champion, remplie de bas en haut
            int shown = Mathf.Clamp(maxEnergy, 0, MaxCrystals);
            for (int i = 0; i < MaxCrystals; i++)
            {
                bool visible = i < shown;
                crystals[i].enabled = visible;
                if (!visible) continue;
                crystals[i].color = i < energy ? new Color(0.55f, 0.85f, 1f) : new Color(0.25f, 0.27f, 0.32f, 0.8f);
            }
            energyText.text = energy + " / " + maxEnergy;
        }

        public void SetHighlight(Color c) { highlight.color = c; }

        void Update()
        {
            // battement : plus le Cœur est bas, plus il bat vite et fort, et sa lueur vire au rouge
            float danger = Mathf.InverseLerp(15f, 3f, hp);
            var g = heartGlow.color;
            float target = 0.3f + danger * 0.3f;
            g.a = Mathf.MoveTowards(g.a, target, Time.deltaTime);
            heartGlow.color = g;
            if (danger <= 0f) return;
            beat += Time.deltaTime * Mathf.Lerp(1.2f, 3.2f, danger);
            if (beat >= 1f) { beat -= 1f; Motion.Punch(0.04f + 0.06f * danger); heartGlow.color = new Color(1f, 0.25f, 0.2f, 0.75f); }
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right) battle.OnRightClick();
            else battle.OnHeartClicked(this);
        }
    }
}
