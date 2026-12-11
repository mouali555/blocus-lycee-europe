using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation
{
    /// <summary>Petits raccourcis pour construire l'interface par code, et le chargement des images.</summary>
    public static class Ui
    {
        static Font font;
        static Sprite softCircle;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            return rt;
        }

        public static Image Image(string name, Transform parent, Vector2 size, Vector2 pos, Color color, Sprite sprite = null, bool raycast = false)
        {
            var img = Rect(name, parent, size, pos).gameObject.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            img.raycastTarget = raycast;
            return img;
        }

        public static Text Text(string name, Transform parent, Vector2 size, Vector2 pos, int fontSize, Color color,
                                TextAnchor align = TextAnchor.MiddleCenter, bool outline = true)
        {
            var t = Rect(name, parent, size, pos).gameObject.AddComponent<Text>();
            t.font = Font;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline)
            {
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0f, 0f, 0f, 0.85f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        /// <summary>Charge une image de Resources/ en Sprite, quel que soit son réglage d'import.</summary>
        // Le projet garde les variables statiques d'une partie à l'autre (lancement rapide de Play) :
        // les images créées pendant la partie précédente sont détruites, on repart donc d'un cache vide.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            cache.Clear();
            missing.Clear();
            softCircle = null;
        }

        static readonly HashSet<string> missing = new HashSet<string>();

        public static Sprite Load(string path)
        {
            Sprite s;
            if (cache.TryGetValue(path, out s) && s != null) return s;
            if (missing.Contains(path)) return null;
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null)
            {
                Debug.LogWarning("Image introuvable : Resources/" + path);
                missing.Add(path);
                return null;
            }
            tex.wrapMode = TextureWrapMode.Clamp;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            cache[path] = s;
            return s;
        }

        public static Sprite CardRecto(string cardId) { return Load("Cards/" + cardId); }
        public static Sprite CardPortrait(string cardId) { return Load("Portraits/" + cardId + "_portrait"); }
        public static Sprite CardBack() { return Load("Cards/card_back"); }

        /// <summary>Disque doux généré à la volée, pour les lueurs et les étincelles.</summary>
        public static Sprite SoftCircle
        {
            get
            {
                if (softCircle != null) return softCircle;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                softCircle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
                return softCircle;
            }
        }
    }
}
