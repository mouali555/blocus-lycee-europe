using ArthurCoeurDePierre;
using CoeurDePierre.Presentation.Art;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation
{
    /// <summary>
    /// Une case du plateau et l'unité qui l'occupe. Le cadre, la forme de la fenêtre du portrait
    /// et l'empreinte de la case vide viennent du plateau (BoardTheme) du champion.
    /// </summary>
    public class UnitView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public const float Width = 170f, Height = 215f;

        public CampId Camp { get; private set; }
        public int Slot { get; private set; }
        public Vector2 Home { get; private set; }
        public Motion Motion { get; private set; }
        public UnitInstance Unit { get; private set; }

        BattleController battle;
        Image empty, frame, portrait, highlight, flash, campGlow, gardeFrame, tagStrip;
        Text nameText, atkText, hpText, tagText;
        CanvasGroup content;
        bool hover;

        public static UnitView Create(BattleController battle, Transform parent, CampId camp, int slot, Vector2 pos, BoardTheme theme)
        {
            var rt = Ui.Rect((camp == CampId.Player ? "Case joueur " : "Case adverse ") + (slot + 1), parent,
                             new Vector2(Width, Height), pos);
            var v = rt.gameObject.AddComponent<UnitView>();
            v.battle = battle;
            v.Camp = camp;
            v.Slot = slot;
            v.Home = pos;

            // case vide : l'empreinte du plateau, qui montre où déposer
            v.empty = Ui.Image("Emplacement", rt, new Vector2(Width, Height), Vector2.zero, Color.white, theme.EmptySlot, raycast: true);

            v.highlight = Ui.Image("Surbrillance", rt, new Vector2(Width + 90f, Height + 90f), Vector2.zero,
                                   new Color(1f, 0.3f, 0.2f, 0f), Ui.SoftCircle);

            var c = Ui.Rect("Unité", rt, new Vector2(Width, Height), Vector2.zero);
            v.content = c.gameObject.AddComponent<CanvasGroup>();
            v.content.blocksRaycasts = false;

            // lueur sous l'unité : couleur de son camp
            v.campGlow = Kit.Glow("Lueur de camp", c, new Vector2(Width + 70f, Height + 60f), new Vector2(0f, -6f),
                                  Kit.WithAlpha(camp == CampId.Player ? theme.AllyGlow : theme.EnemyGlow, 0.3f));
            Ui.Image("Ombre", c, new Vector2(Width + 30f, 46f), new Vector2(0f, -Height / 2f - 4f), new Color(0f, 0f, 0f, 0.55f), Ui.SoftCircle);
            v.frame = Ui.Image("Cadre", c, new Vector2(Width, Height), Vector2.zero, Color.white, theme.UnitFrame);

            // le portrait est découpé à la forme de fenêtre du plateau (arche, pixels, biseaux...)
            var wr = BoardTheme.WindowRect;
            var windowPos = new Vector2(wr.center.x - Width / 2f, wr.center.y - Height / 2f);
            var window = Ui.Image("Fenêtre", c, wr.size, windowPos, Color.white, theme.PortraitWindow);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            v.portrait = Ui.Image("Portrait", window.transform, wr.size, Vector2.zero, Color.white);
            v.flash = Ui.Image("Flash", window.transform, wr.size, Vector2.zero, new Color(1f, 0.2f, 0.1f, 0f));
            var vignette = Ui.Image("Ombre du portrait", window.transform, wr.size, Vector2.zero, new Color(0f, 0f, 0f, 0.45f), Kit.Vignette);
            vignette.raycastTarget = false;

            v.gardeFrame = Kit.Sliced("Garde", c, new Vector2(Width + 10f, Height + 10f), Vector2.zero, Kit.FrameSpriteColored(new Color(1f, 0.82f, 0.35f)), Color.clear);

            v.nameText = Kit.Text("Nom", c, new Vector2(Width - 16f, 26f), new Vector2(0f, -64f), Kit.Face.Heading, 15, theme.Ink);
            v.nameText.resizeTextForBestFit = true; v.nameText.resizeTextMinSize = 10; v.nameText.resizeTextMaxSize = 15;
            v.nameText.horizontalOverflow = HorizontalWrapMode.Wrap; v.nameText.verticalOverflow = VerticalWrapMode.Truncate;

            Ui.Image("Gemme ATQ", c, new Vector2(52f, 52f), new Vector2(-62f, -94f), Color.white, Kit.Gem(new Color(0.9f, 0.22f, 0.15f)));
            Ui.Image("Gemme PV", c, new Vector2(52f, 52f), new Vector2(62f, -94f), Color.white, Kit.Gem(new Color(0.25f, 0.8f, 0.35f)));
            v.atkText = Kit.Text("ATQ", c, new Vector2(52f, 40f), new Vector2(-62f, -93f), theme.NumberFace, 24, Color.white);
            v.hpText = Kit.Text("PV", c, new Vector2(52f, 40f), new Vector2(62f, -93f), theme.NumberFace, 24, Color.white);

            v.tagStrip = Ui.Image("Bandeau d'état", c, new Vector2(Width - 14f, 22f), new Vector2(0f, 88f), new Color(0f, 0f, 0f, 0.7f));
            v.tagText = Kit.Text("Statut", c, new Vector2(Width - 10f, 22f), new Vector2(0f, 88f), Kit.Face.Label, 12, new Color(1f, 0.86f, 0.45f));
            v.tagText.resizeTextForBestFit = true; v.tagText.resizeTextMinSize = 8; v.tagText.resizeTextMaxSize = 12;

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
            tagStrip.enabled = tags.Length > 0;
            gardeFrame.color = Unit.HasGarde ? Color.white : Color.clear;
        }

        public void SetHp(int hp, int max)
        {
            hpText.text = hp.ToString();
            hpText.color = hp < max ? new Color(1f, 0.72f, 0.65f) : Color.white;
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
            // la case vide s'éclaire un peu au survol ; la Garde scintille doucement
            float e = hover && Unit == null ? 1f : 0.8f;
            empty.color = Color.Lerp(empty.color, new Color(e, e, e, 1f), 0.2f);
            if (Unit != null && Unit.HasGarde)
                gardeFrame.color = new Color(1f, 1f, 1f, 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 2.5f + Slot));
        }

        public void OnPointerEnter(PointerEventData e)
        {
            hover = true;
            if (Unit != null) battle.ShowPreview(Unit.DisplayDef.Id);
        }

        public void OnPointerExit(PointerEventData e) { hover = false; battle.HidePreview(); }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right) battle.OnRightClick();
            else battle.OnSlotClicked(this);
        }
    }
}
