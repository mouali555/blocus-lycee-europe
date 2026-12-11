using ArthurCoeurDePierre;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation
{
    /// <summary>Une case du plateau et l'unité qui l'occupe : portrait, ATQ, PV, Garde, Silence.</summary>
    public class UnitView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public const float Width = 170f, Height = 215f;

        public CampId Camp { get; private set; }
        public int Slot { get; private set; }
        public Vector2 Home { get; private set; }
        public Motion Motion { get; private set; }
        public UnitInstance Unit { get; private set; }

        BattleController battle;
        Image frame, portrait, highlight, flash;
        Text nameText, atkText, hpText, tagText;
        CanvasGroup content;
        Color baseFrame;

        public static UnitView Create(BattleController battle, Transform parent, CampId camp, int slot, Vector2 pos)
        {
            var rt = Ui.Rect((camp == CampId.Player ? "Case joueur " : "Case adverse ") + (slot + 1), parent,
                             new Vector2(Width, Height), pos);
            var v = rt.gameObject.AddComponent<UnitView>();
            v.battle = battle;
            v.Camp = camp;
            v.Slot = slot;
            v.Home = pos;

            // case vide : un cadre discret qui montre où déposer
            Ui.Image("Emplacement", rt, new Vector2(Width, Height), Vector2.zero, new Color(1f, 1f, 1f, 0.07f), raycast: true);

            v.highlight = Ui.Image("Surbrillance", rt, new Vector2(Width + 70f, Height + 70f), Vector2.zero,
                                   new Color(1f, 0.3f, 0.2f, 0f), Ui.SoftCircle);

            var c = Ui.Rect("Unité", rt, new Vector2(Width, Height), Vector2.zero);
            v.content = c.gameObject.AddComponent<CanvasGroup>();
            v.content.blocksRaycasts = false;
            v.baseFrame = camp == CampId.Player ? new Color(0.25f, 0.55f, 0.35f) : new Color(0.6f, 0.22f, 0.2f);
            v.frame = Ui.Image("Cadre", c, new Vector2(Width, Height), Vector2.zero, v.baseFrame);
            v.portrait = Ui.Image("Portrait", c, new Vector2(Width - 12f, 150f), new Vector2(0f, 26f), Color.white);
            v.flash = Ui.Image("Flash", c, new Vector2(Width - 12f, 150f), new Vector2(0f, 26f), new Color(1f, 0.2f, 0.1f, 0f));
            v.nameText = Ui.Text("Nom", c, new Vector2(Width - 8f, 26f), new Vector2(0f, -62f), 15, Color.white);
            Ui.Image("Fond ATQ", c, new Vector2(56f, 34f), new Vector2(-50f, -90f), new Color(0.55f, 0.12f, 0.1f, 0.95f));
            Ui.Image("Fond PV", c, new Vector2(56f, 34f), new Vector2(50f, -90f), new Color(0.12f, 0.42f, 0.2f, 0.95f));
            v.atkText = Ui.Text("ATQ", c, new Vector2(56f, 34f), new Vector2(-50f, -90f), 22, Color.white);
            v.hpText = Ui.Text("PV", c, new Vector2(56f, 34f), new Vector2(50f, -90f), 22, Color.white);
            v.tagText = Ui.Text("Statut", c, new Vector2(Width, 24f), new Vector2(0f, 92f), 15, new Color(1f, 0.85f, 0.4f));

            v.Motion = rt.gameObject.AddComponent<Motion>();
            v.Motion.tiltFromVelocity = 0.01f;
            v.Motion.Teleport(pos);
            v.SetUnit(null);
            return v;
        }

        public bool HasUnit { get { return Unit != null && Unit.CurrentHp > 0; } }

        public void SetUnit(UnitInstance u)
        {
            Unit = (u != null && u.CurrentHp > 0) ? u : null;
            content.alpha = Unit != null ? 1f : 0f;
            if (Unit == null) return;

            portrait.sprite = Ui.CardPortrait(Unit.DisplayDef.Id);
            portrait.color = Unit.Silenced ? new Color(0.45f, 0.45f, 0.5f) : Color.white;
            nameText.text = Unit.DisplayName;
            atkText.text = Unit.EffectiveAtk.ToString();
            SetHp(Unit.CurrentHp, Unit.MaxHp);

            string tags = "";
            if (Unit.HasGarde) tags += "GARDE  ";
            if (Unit.Silenced) tags += "SILENCE  ";
            if (Unit.DamageReduction > 0) tags += "-" + Unit.DamageReduction + " DÉG.  ";
            if (Unit.MaxAttacksPerTurn > 1) tags += "x" + Unit.MaxAttacksPerTurn + " ATQ  ";
            if (Unit.HasEsquive) tags += "ESQUIVE  ";
            if (Unit.PoisonTurns > 0) tags += "POISON  ";
            tagText.text = tags.Trim();
            frame.color = Unit.HasGarde ? new Color(0.85f, 0.65f, 0.2f) : baseFrame;
        }

        public void SetHp(int hp, int max)
        {
            hpText.text = hp.ToString();
            hpText.color = hp < max ? new Color(1f, 0.6f, 0.55f) : Color.white;
        }

        public void SetHighlight(Color c) { highlight.color = c; }

        public void Flash(Color c) { flash.color = c; }

        public void FadeOut() { content.alpha = 0f; }

        void Update()
        {
            if (flash.color.a > 0f)
            {
                var c = flash.color;
                c.a = Mathf.MoveTowards(c.a, 0f, Time.deltaTime * 3f);
                flash.color = c;
            }
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (Unit != null) battle.ShowPreview(Unit.DisplayDef.Id);
        }

        public void OnPointerExit(PointerEventData e) { battle.HidePreview(); }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right) battle.OnRightClick();
            else battle.OnSlotClicked(this);
        }
    }
}
