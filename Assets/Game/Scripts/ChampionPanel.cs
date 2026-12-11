using ArthurCoeurDePierre;
using CoeurDePierre.Presentation.Art;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation
{
    /// <summary>
    /// Une stèle du menu : le champion se tient devant une fenêtre ouverte sur son propre plateau,
    /// et déborde du cadre. Se soulève au survol, s'illumine quand il est choisi ; double-clic pour combattre.
    /// </summary>
    public class ChampionPanel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public const float W = 290f, H = 430f;

        public ChampionId id;
        public Vector2 home;
        public Motion motion;
        public bool selected;

        MainMenu menu;
        Image glow, frame, art, shadow, keystone;
        RawImage window;
        Text nameText, territoryText;
        Color accent, primary;
        bool hover;
        float lit;   // 0 = au repos, 1 = choisi

        public static ChampionPanel Create(MainMenu menu, Transform parent, ChampionDef def, Vector2 pos)
        {
            var rt = Ui.Rect("Champion " + def.Name, parent, new Vector2(W, H), pos);
            var p = rt.gameObject.AddComponent<ChampionPanel>();
            p.menu = menu;
            p.id = def.Id;
            p.home = pos;
            p.accent = MainMenu.Accent(def);
            p.primary = MainMenu.Primary(def);
            var theme = BoardThemes.For(def);

            p.shadow = Ui.Image("Ombre", rt, new Vector2(380f, 110f), new Vector2(0f, -H / 2f - 6f), new Color(0f, 0f, 0f, 0.7f), Ui.SoftCircle);
            p.glow = Kit.Glow("Lueur", rt, new Vector2(560f, 760f), new Vector2(0f, 30f), Kit.WithAlpha(theme.Primary, 0f));

            // le corps de pierre, cliquable
            var body = Kit.Panel("Stèle", rt, new Vector2(W, H), Vector2.zero, Color.white, true);
            p.frame = body.transform.Find("Filet d'or").GetComponent<Image>();

            // la fenêtre ouverte sur le plateau du champion, glissée sous le filet d'or
            var winRt = Ui.Rect("Fenêtre sur le plateau", body.transform, new Vector2(W - 28f, H - 28f), Vector2.zero);
            p.window = winRt.gameObject.AddComponent<RawImage>();
            var bg = theme.Background();
            p.window.texture = bg.texture;
            float uw = (W - 28f) / (H - 28f) * (1080f / 1920f);
            p.window.uvRect = new Rect(0.5f - uw / 2f, 0f, uw, 1f);
            p.window.raycastTarget = false;
            winRt.SetSiblingIndex(p.frame.transform.GetSiblingIndex());
            var shade = Ui.Image("Ombre basse", winRt, new Vector2(W - 28f, 260f), new Vector2(0f, -(H - 28f) / 2f + 130f), new Color(0f, 0f, 0f, 0.9f), Kit.Fade);
            var top = Ui.Image("Ombre haute", winRt, new Vector2(W - 28f, 120f), new Vector2(0f, (H - 28f) / 2f - 60f), new Color(0f, 0f, 0f, 0.55f), Kit.Fade);
            top.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            shade.raycastTarget = top.raycastTarget = false;

            // le champion, qui dépasse du cadre par le haut
            var sprite = Ui.Load("Champions/" + System.IO.Path.GetFileNameWithoutExtension(def.SpriteResource));
            p.art = Ui.Image("Champion", rt, new Vector2(236f, 470f), new Vector2(0f, 72f), Color.white, sprite);
            p.art.preserveAspect = true;

            // plaque du nom
            var plate = Kit.Sliced("Plaque du nom", rt, new Vector2(236f, 64f), new Vector2(0f, -140f), Kit.Plaque(new Color(0.09f, 0.085f, 0.1f)), Color.white);
            p.nameText = Kit.Text("Nom", plate.transform, new Vector2(236f, 64f), new Vector2(0f, 2f), Kit.Face.Title, 34, p.primary, TextAnchor.MiddleCenter, true);
            p.nameText.text = def.Name.ToUpperInvariant();
            p.territoryText = Kit.Text("Territoire", rt, new Vector2(W - 20f, 26f), new Vector2(0f, -186f), Kit.Face.Body, 17, Kit.Muted);
            p.territoryText.text = def.TerritoryName;
            p.territoryText.fontStyle = FontStyle.Italic;
            p.keystone = Ui.Image("Clé de voûte", rt, new Vector2(30f, 30f), new Vector2(0f, H / 2f), Color.white, Kit.Diamond);
            p.keystone.transform.SetSiblingIndex(p.art.transform.GetSiblingIndex());   // derrière le champion

            p.motion = rt.gameObject.AddComponent<Motion>();
            p.motion.tiltFromVelocity = 0.012f;
            p.motion.Teleport(pos);
            return p;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            lit = Mathf.MoveTowards(lit, selected ? 1f : 0f, dt * 3f);
            float h = hover ? 1f : 0f;

            float glowA = selected ? 0.45f + 0.12f * Mathf.Sin(t * 2.2f) : h * 0.25f;
            var gc = glow.color; gc.a = Mathf.MoveTowards(gc.a, glowA, dt * 2.5f); glow.color = gc;

            // les champions non choisis restent dans la pénombre
            float bright = Mathf.Lerp(0.5f, 1f, Mathf.Max(lit, h * 0.7f));
            art.color = new Color(bright, bright, bright * 1.04f, 1f);
            window.color = new Color(bright * 0.85f, bright * 0.85f, bright * 0.9f, 1f);
            frame.color = Color.Lerp(new Color(0.75f, 0.7f, 0.6f), Color.white, lit);
            frame.sprite = selected ? Kit.FrameSpriteColored(Color.Lerp(primary, Kit.Gold, 0.35f)) : Kit.FrameSprite;
            keystone.rectTransform.localScale = Vector3.one * (1f + lit * 0.25f + (selected ? Mathf.Sin(t * 3f) * 0.06f : 0f));
            territoryText.color = Color.Lerp(Kit.Muted * 0.8f, Kit.Parchment, lit);

            // le champion choisi respire doucement
            float breathe = selected ? 1f + Mathf.Sin(t * 1.6f) * 0.012f : 1f;
            art.rectTransform.localScale = new Vector3(breathe, breathe, 1f);

            if (!menu.Leaving) motion.targetPos = home + (hover && !selected ? new Vector2(0f, 16f) : Vector2.zero) + (selected ? new Vector2(0f, 10f) : Vector2.zero);
            var sc = shadow.color; sc.a = 0.7f - (hover || selected ? 0.2f : 0f); shadow.color = sc;
        }

        public void OnPointerEnter(PointerEventData e) { hover = true; AudioManager.Play("NavTick"); }
        public void OnPointerExit(PointerEventData e) { hover = false; }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            if (e.clickCount >= 2) { menu.Select(id, false); menu.Fight(); return; }
            if (!selected) menu.Select(id, true);
        }
    }
}
