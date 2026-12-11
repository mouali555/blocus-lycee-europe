using ArthurCoeurDePierre;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation
{
    /// <summary>Un champion du menu : se soulève au survol, brille quand il est choisi, double-clic pour combattre.</summary>
    public class ChampionPanel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public ChampionId id;
        public Vector2 home;
        public Motion motion;
        public bool selected;

        MainMenu menu;
        Image glow, frame;
        Color accent, primary;
        bool hover;

        public static ChampionPanel Create(MainMenu menu, Transform parent, ChampionDef def, Vector2 pos)
        {
            var rt = Ui.Rect("Champion " + def.Name, parent, new Vector2(290f, 400f), pos);
            var p = rt.gameObject.AddComponent<ChampionPanel>();
            p.menu = menu;
            p.id = def.Id;
            p.home = pos;
            p.accent = MainMenu.Accent(def);
            p.primary = MainMenu.Primary(def);
            p.glow = Ui.Image("Lueur", rt, new Vector2(420f, 520f), Vector2.zero, new Color(p.accent.r, p.accent.g, p.accent.b, 0f), Ui.SoftCircle);
            p.frame = Ui.Image("Cadre", rt, new Vector2(290f, 400f), Vector2.zero, new Color(0.08f, 0.07f, 0.07f, 0.9f), raycast: true);
            var art = Ui.Image("Silhouette", rt, new Vector2(270f, 320f), new Vector2(0f, 30f), Color.white,
                               Ui.Load("Champions/" + System.IO.Path.GetFileNameWithoutExtension(def.SpriteResource)));
            art.preserveAspect = true;
            var name = Ui.Text("Nom", rt, new Vector2(290f, 50f), new Vector2(0f, -160f), 38, p.primary);
            name.text = def.Name.ToUpperInvariant();
            p.motion = rt.gameObject.AddComponent<Motion>();
            p.motion.tiltFromVelocity = 0.012f;
            p.motion.Teleport(pos);
            return p;
        }

        void Update()
        {
            float a = selected ? 0.55f + 0.15f * Mathf.Sin(Time.unscaledTime * 3f) : (hover ? 0.3f : 0f);
            var c = glow.color;
            c.a = Mathf.MoveTowards(c.a, a, Time.unscaledDeltaTime * 3f);
            glow.color = c;
            frame.color = Color.Lerp(new Color(0.08f, 0.07f, 0.07f, 0.9f),
                                     new Color(primary.r * 0.35f, primary.g * 0.35f, primary.b * 0.35f, 0.95f), selected ? 1f : 0f);
            if (!menu.Leaving) motion.targetPos = home + (hover && !selected ? new Vector2(0f, 18f) : Vector2.zero);
        }

        public void OnPointerEnter(PointerEventData e) { hover = true; AudioManager.Play("NavTick"); }
        public void OnPointerExit(PointerEventData e) { hover = false; }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.clickCount >= 2) { menu.Select(id, false); menu.Fight(); return; }
            if (!selected) menu.Select(id, true);
        }
    }
}
