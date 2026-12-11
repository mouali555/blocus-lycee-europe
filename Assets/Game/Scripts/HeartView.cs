using ArthurCoeurDePierre;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation
{
    /// <summary>Le Cœur de pierre d'un camp : PV, battement qui s'accélère quand il faiblit, cible d'attaque.</summary>
    public class HeartView : MonoBehaviour, IPointerClickHandler
    {
        public CampId Camp { get; private set; }
        public Vector2 Home { get; private set; }
        public Motion Motion { get; private set; }

        BattleController battle;
        Image stone, highlight, champion;
        Text hpText, nameText, energyText;
        int hp = 35, max = 35;
        float beat;

        public static HeartView Create(BattleController battle, Transform parent, CampId camp, Vector2 pos, string champ, string displayName)
        {
            var rt = Ui.Rect(camp == CampId.Player ? "Cœur joueur" : "Cœur adverse", parent, new Vector2(230f, 230f), pos);
            var v = rt.gameObject.AddComponent<HeartView>();
            v.battle = battle;
            v.Camp = camp;
            v.Home = pos;
            v.highlight = Ui.Image("Surbrillance", rt, new Vector2(330f, 330f), Vector2.zero, new Color(1f, 0.3f, 0.2f, 0f), Ui.SoftCircle);
            v.champion = Ui.Image("Champion", rt, new Vector2(210f, 210f), new Vector2(0f, 10f), Color.white,
                                  Ui.Load("Champions/champ_" + champ), raycast: true);
            v.champion.preserveAspect = true;
            v.stone = Ui.Image("Pierre", rt, new Vector2(120f, 60f), new Vector2(0f, -80f), new Color(0.25f, 0.22f, 0.22f, 0.95f));
            v.hpText = Ui.Text("PV", rt, new Vector2(120f, 60f), new Vector2(0f, -80f), 34, Color.white);
            v.nameText = Ui.Text("Nom", rt, new Vector2(240f, 30f), new Vector2(0f, -125f), 18, new Color(1f, 0.9f, 0.7f));
            v.nameText.text = displayName;
            v.energyText = Ui.Text("Énergie", rt, new Vector2(240f, 30f), new Vector2(0f, 118f), 18, new Color(0.6f, 0.85f, 1f));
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
            stone.color = Color.Lerp(new Color(0.25f, 0.22f, 0.22f, 0.95f), new Color(0.65f, 0.1f, 0.08f, 0.95f), t);
        }

        public void SetEnergy(int energy, int maxEnergy)
        {
            energyText.text = "Énergie " + energy + " / " + maxEnergy;
        }

        public void SetHighlight(Color c) { highlight.color = c; }

        void Update()
        {
            // battement : plus le Cœur est bas, plus il bat vite et fort
            float danger = Mathf.InverseLerp(15f, 3f, hp);
            if (danger <= 0f) return;
            beat += Time.deltaTime * Mathf.Lerp(1.2f, 3.2f, danger);
            if (beat >= 1f) { beat -= 1f; Motion.Punch(0.04f + 0.06f * danger); }
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right) battle.OnRightClick();
            else battle.OnHeartClicked(this);
        }
    }
}
