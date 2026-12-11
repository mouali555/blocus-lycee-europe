using ArthurCoeurDePierre;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation
{
    /// <summary>Une carte de la main du joueur : survol, glisser-déposer, lueur quand elle est jouable.</summary>
    public class CardView : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public const float Width = 180f, Height = 270f;

        public DeckCardInstance Card { get; private set; }
        public Motion Motion { get; private set; }
        public bool Playable { get; set; }
        public bool IsDragging { get; private set; }
        public bool Leaving { get; set; }

        BattleController battle;
        Image glow, art;
        CanvasGroup group;

        public static CardView Create(BattleController battle, Transform parent, DeckCardInstance card)
        {
            var rt = Ui.Rect("Carte " + card.DisplayName, parent, new Vector2(Width, Height), Vector2.zero);
            var view = rt.gameObject.AddComponent<CardView>();
            view.battle = battle;
            view.Card = card;
            view.group = rt.gameObject.AddComponent<CanvasGroup>();
            view.glow = Ui.Image("Lueur", rt, new Vector2(Width + 60f, Height + 60f), Vector2.zero,
                                 new Color(1f, 0.82f, 0.3f, 0f), Ui.SoftCircle);
            view.glow.type = Image.Type.Simple;
            // zone invisible qui descend sous la carte : quand la carte se soulève au survol,
            // la souris reste dessus et la carte ne clignote pas
            Ui.Image("Zone de survol", rt, new Vector2(Width, Height + 260f), new Vector2(0f, -130f),
                     new Color(0f, 0f, 0f, 0f), raycast: true);
            view.art = Ui.Image("Recto", rt, new Vector2(Width, Height), Vector2.zero, Color.white,
                                Ui.CardRecto(card.Def.Id), raycast: true);
            view.art.preserveAspect = true;
            view.Motion = rt.gameObject.AddComponent<Motion>();
            return view;
        }

        void Update()
        {
            // la lueur des cartes jouables respire doucement
            float a = Playable && !IsDragging ? 0.45f + 0.2f * Mathf.Sin(Time.time * 3.2f) : 0f;
            var c = glow.color;
            c.a = Mathf.MoveTowards(c.a, a, Time.deltaTime * 3f);
            glow.color = c;
        }

        public void SetAlpha(float a) { group.alpha = a; }
        public void SetInteractable(bool on) { group.blocksRaycasts = on; }

        public void OnPointerEnter(PointerEventData e) { battle.OnCardHover(this, true); }
        public void OnPointerExit(PointerEventData e) { battle.OnCardHover(this, false); }

        public void OnPointerClick(PointerEventData e)
        {
            if (!IsDragging) Motion.Punch(0.08f);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (!battle.CanDragCard(this)) { Motion.Shake(8f, 0.25f); AudioManager.Play("Refuse"); return; }
            IsDragging = true;
            transform.SetAsLastSibling();
            Motion.targetScale = 0.9f;
            Motion.targetRot = 0f;
            AudioManager.Play("Click");
        }

        public void OnDrag(PointerEventData e)
        {
            if (!IsDragging) return;
            Motion.targetPos = battle.ScreenToBoard(e.position) + new Vector2(0f, 40f);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!IsDragging) return;
            IsDragging = false;
            battle.OnCardDropped(this, battle.ScreenToBoard(e.position));
        }
    }
}
