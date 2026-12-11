using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation.Art
{
    /// <summary>
    /// Le socle visuel commun à tout le jeu : palette, polices et matières (pierre sombre, or gravé, lumière de lune).
    /// Toutes les images sont peintes par code une seule fois puis gardées en mémoire.
    /// Voir DIRECTION_ARTISTIQUE.md à la racine du projet.
    /// </summary>
    public static class Kit
    {
        // ------------------------------------------------------------------ palette du socle

        public static readonly Color Gold = new Color(0.93f, 0.76f, 0.42f);
        public static readonly Color GoldPale = new Color(1f, 0.94f, 0.76f);
        public static readonly Color GoldDeep = new Color(0.52f, 0.34f, 0.13f);
        public static readonly Color Basalt = new Color(0.07f, 0.08f, 0.105f);
        public static readonly Color BasaltLight = new Color(0.17f, 0.18f, 0.22f);
        public static readonly Color Ink = new Color(0.025f, 0.03f, 0.045f);
        public static readonly Color Parchment = new Color(0.94f, 0.9f, 0.8f);
        public static readonly Color Muted = new Color(0.7f, 0.68f, 0.63f);
        public static readonly Color Moon = new Color(0.62f, 0.72f, 1f);
        public static readonly Color Blood = new Color(0.62f, 0.12f, 0.08f);

        // ------------------------------------------------------------------ mémoire

        static readonly Dictionary<string, Object> cache = new Dictionary<string, Object>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { cache.Clear(); }

        public static T Cached<T>(string key, System.Func<T> make) where T : Object
        {
            Object o;
            if (cache.TryGetValue(key, out o) && o != null) return (T)o;
            T made = make();
            cache[key] = made;
            return made;
        }

        // ------------------------------------------------------------------ polices

        public enum Face { Title, Heading, Body, Label, Tech }

        public static Font FontFor(Face face)
        {
            switch (face)
            {
                case Face.Title: return Cached("font.title", () => OsFont(new[] { "Perpetua Titling MT Bold", "Castellar", "Constantia Bold", "Georgia" }));
                case Face.Heading: return Cached("font.heading", () => OsFont(new[] { "Constantia Bold", "Palatino Linotype Bold", "Georgia Bold", "Cambria Bold" }));
                case Face.Body: return Cached("font.body", () => OsFont(new[] { "Constantia", "Palatino Linotype", "Georgia", "Cambria" }));
                case Face.Tech: return Cached("font.tech", () => OsFont(new[] { "Bahnschrift", "Segoe UI Bold", "Consolas", "Arial" }));
                default: return Cached("font.label", () => OsFont(new[] { "Segoe UI Bold", "Bahnschrift", "Segoe UI", "Arial" }));
            }
        }

        static Font OsFont(string[] names)
        {
            Font f = null;
            try { f = Font.CreateDynamicFontFromOSFont(names, 48); } catch { f = null; }
            return f != null ? f : Ui.Font;
        }

        /// <summary>Texte du jeu : police du socle, ombre douce, et pour les titres un dégradé doré gravé.</summary>
        public static Text Text(string name, Transform parent, Vector2 size, Vector2 pos, Face face, int fontSize, Color color,
                                TextAnchor align = TextAnchor.MiddleCenter, bool engraved = false)
        {
            var t = Ui.Rect(name, parent, size, pos).gameObject.AddComponent<Text>();
            t.font = FontFor(face);
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            if (engraved)
            {
                var g = t.gameObject.AddComponent<GradientText>();
                g.top = Color.Lerp(color, Color.white, 0.55f);
                g.bottom = Color.Lerp(color, GoldDeep, 0.55f);
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0.12f, 0.06f, 0.02f, 0.9f);
                o.effectDistance = new Vector2(1.5f, -1.5f);
            }
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.75f);
            s.effectDistance = new Vector2(0f, -Mathf.Max(2f, fontSize * 0.06f));
            return t;
        }

        /// <summary>Espace les lettres (« L E S  Q U A T R E ») pour les petites capitales décoratives.</summary>
        public static string Spaced(string s, int spaces = 1)
        {
            var sb = new System.Text.StringBuilder();
            string gap = new string(' ', spaces);
            for (int i = 0; i < s.Length; i++)
            {
                sb.Append(s[i]);
                if (i < s.Length - 1) sb.Append(s[i] == ' ' ? gap + gap : gap);
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ fabrication d'éléments

        public static Image Sliced(string name, Transform parent, Vector2 size, Vector2 pos, Sprite sprite, Color color, bool raycast = false)
        {
            var img = Ui.Image(name, parent, size, pos, color, sprite, raycast);
            img.type = Image.Type.Sliced;
            return img;
        }

        /// <summary>Panneau de pierre sombre biseautée, à double filet d'or.</summary>
        public static Image Panel(string name, Transform parent, Vector2 size, Vector2 pos, Color tint, bool raycast = false)
        {
            var img = Sliced(name, parent, size, pos, PanelSprite, tint, raycast);
            var frame = Sliced("Filet d'or", img.transform, size, Vector2.zero, FrameSprite, Color.white);
            frame.transform.SetAsLastSibling();
            return img;
        }

        public static Image Glow(string name, Transform parent, Vector2 size, Vector2 pos, Color color)
        {
            return Ui.Image(name, parent, size, pos, color, Ui.SoftCircle);
        }

        // ------------------------------------------------------------------ matières peintes

        /// <summary>Basalte raccordable (motif qui se répète sans couture).</summary>
        public static Sprite StoneGrain
        {
            get
            {
                return Cached("spr.stonegrain", () =>
                {
                    const int n = 256;
                    var p = new Paint(n, n, Color.clear);
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            float u = x / (float)n * 8f, v = y / (float)n * 8f;
                            float f = Paint.Fbm(u, v, 4, 11, 8);
                            float vein = Paint.Ridge(u * 0.5f + 3f, v * 0.5f, 3, 29, 4);
                            float speck = Paint.Noise(x * 0.9f, y * 0.9f, 77, 0) > 0.93f ? 0.35f : 0f;
                            float l = (f - 0.5f) * 0.9f + Mathf.Pow(vein, 12f) * 0.6f + speck;
                            p.Px[y * n + x] = l > 0f ? new Color(1f, 1f, 1f, Mathf.Clamp01(l)) : new Color(0f, 0f, 0f, Mathf.Clamp01(-l * 1.4f));
                        }
                    var s = p.ToSprite(default(Vector4), true);
                    return s;
                });
            }
        }

        /// <summary>Pierre sombre biseautée (sans filet). Bord de 40 px pour l'étirement en 9 parties.</summary>
        public static Sprite PanelSprite
        {
            get
            {
                return Cached("spr.panel", () =>
                {
                    const int n = 128; const float r = 10f;
                    var p = new Paint(n, n, Color.clear);
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            float d = RoundRectDist(x + 0.5f, y + 0.5f, n, n, r);
                            if (d > 0.5f) continue;
                            float inside = -d;
                            float t = y / (float)n;
                            Color c = Color.Lerp(Basalt * 0.9f, BasaltLight * 0.85f, t * 0.8f);
                            c.a = 0.96f;
                            if (inside < 3f) c = Color.Lerp(c, t > 0.5f ? BasaltLight * 1.6f : Ink, 0.7f * (1f - inside / 3f));
                            else if (inside < 18f) c = Color.Lerp(c, Ink, 0.35f * (1f - (inside - 3f) / 15f)); // ombre interne
                            c.a *= Mathf.Clamp01(0.5f - d);
                            p.Px[y * n + x] = c;
                        }
                    return p.ToSprite(new Vector4(40, 40, 40, 40));
                });
            }
        }

        /// <summary>Double filet d'or avec losanges aux angles, centre transparent.</summary>
        public static Sprite FrameSprite { get { return Cached("spr.frame", () => MakeFrame(Gold, 128, true)); } }

        public static Sprite FrameSpriteColored(Color c) { return Cached("spr.frame." + ColorKey(c), () => MakeFrame(c, 128, true)); }

        static Sprite MakeFrame(Color gold, int n, bool corners)
        {
            var p = new Paint(n, n, Color.clear);
            Color light = Color.Lerp(gold, Color.white, 0.45f), dark = Color.Lerp(gold, GoldDeep, 0.6f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = -RoundRectDist(x + 0.5f, y + 0.5f, n, n, 10f);
                    float t = y / (float)n;
                    Color shade = Color.Lerp(dark, light, t);
                    float outer = Band(d, 4f, 2.2f), inner = Band(d, 10f, 1.1f);
                    float a = Mathf.Max(outer, inner * 0.85f);
                    if (a > 0f) p.Blend(x, y, shade, a);
                }
            if (corners)
            {
                foreach (var c in new[] { new Vector2(10, 10), new Vector2(n - 10, 10), new Vector2(10, n - 10), new Vector2(n - 10, n - 10) })
                {
                    DiamondAt(p, c.x, c.y, 7f, light, dark);
                    p.Glow(c.x, c.y, 12f, gold, 0.25f);
                }
            }
            return p.ToSprite(new Vector4(40, 40, 40, 40));
        }

        /// <summary>Plaque de bouton biseautée, couleur de fond au choix, liseré d'or.</summary>
        public static Sprite Plaque(Color fill)
        {
            return Cached("spr.plaque." + ColorKey(fill), () =>
            {
                const int w = 128, h = 96; const float r = 14f;
                var p = new Paint(w, h, Color.clear);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float d = RoundRectDist(x + 0.5f, y + 0.5f, w, h, r);
                        if (d > 0.5f) continue;
                        float inside = -d, t = y / (float)h;
                        Color c = Color.Lerp(fill * 0.55f, Color.Lerp(fill, Color.white, 0.12f), t);
                        c.a = 1f;
                        if (t > 0.55f && inside > 4f) c = Color.Lerp(c, Color.white, 0.10f * (t - 0.55f) / 0.45f); // reflet
                        if (inside < 2.5f) c = Color.Lerp(GoldDeep, Gold, t);
                        else if (inside < 4.5f) c = Color.Lerp(c, Ink, 0.6f);
                        c.a *= Mathf.Clamp01(0.5f - d);
                        p.Px[y * w + x] = c;
                    }
                return p.ToSprite(new Vector4(36, 36, 36, 36));
            });
        }

        /// <summary>Vignettage : bords sombres, centre transparent.</summary>
        public static Sprite Vignette
        {
            get
            {
                return Cached("spr.vignette", () =>
                {
                    const int n = 256;
                    var p = new Paint(n, n, Color.clear);
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                            float d = Mathf.Sqrt(dx * dx * 0.85f + dy * dy);
                            float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.35f, d));
                            p.Px[y * n + x] = new Color(0f, 0f, 0f, a);
                        }
                    return p.ToSprite();
                });
            }
        }

        /// <summary>Rayon de lumière : fort en haut, s'efface vers le bas, bords doux.</summary>
        public static Sprite Ray
        {
            get
            {
                return Cached("spr.ray", () =>
                {
                    const int w = 64, h = 256;
                    var p = new Paint(w, h, Color.clear);
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            float t = y / (float)(h - 1);
                            float spread = Mathf.Lerp(0.35f, 1f, 1f - t);
                            float dx = Mathf.Abs((x + 0.5f) / w * 2f - 1f) / spread;
                            float a = Mathf.Clamp01(1f - dx * dx) * Mathf.Pow(t, 1.6f);
                            p.Px[y * w + x] = new Color(1f, 1f, 1f, a);
                        }
                    return p.ToSprite();
                });
            }
        }

        /// <summary>Dégradé vertical : opaque en bas, transparent en haut.</summary>
        public static Sprite Fade
        {
            get
            {
                return Cached("spr.fade", () =>
                {
                    var p = new Paint(4, 128, Color.clear);
                    for (int y = 0; y < 128; y++)
                        for (int x = 0; x < 4; x++)
                            p.Px[y * 4 + x] = new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, y / 127f));
                    return p.ToSprite();
                });
            }
        }

        /// <summary>Losange d'or facetté.</summary>
        public static Sprite Diamond
        {
            get
            {
                return Cached("spr.diamond", () =>
                {
                    var p = new Paint(48, 48, Color.clear);
                    DiamondAt(p, 24f, 24f, 20f, GoldPale, GoldDeep);
                    return p.ToSprite();
                });
            }
        }

        /// <summary>Filet décoratif : ligne d'or qui s'efface aux extrémités, losange central et perles.</summary>
        public static Sprite Divider
        {
            get
            {
                return Cached("spr.divider", () =>
                {
                    const int w = 640, h = 40;
                    var p = new Paint(w, h, Color.clear);
                    float cy = h / 2f;
                    for (int x = 0; x < w; x++)
                    {
                        float fromC = Mathf.Abs(x - w / 2f) / (w / 2f);
                        float a = Mathf.Clamp01(1f - fromC * fromC) * (fromC > 0.05f ? 1f : 0f);
                        for (int y = 0; y < h; y++)
                        {
                            float dy = Mathf.Abs(y + 0.5f - cy);
                            float line = Mathf.Clamp01(1.4f - dy) * a;
                            float thin = Mathf.Clamp01(0.9f - Mathf.Abs(dy - 5f)) * a * 0.45f * (fromC < 0.6f ? 1f : 0f);
                            if (line > 0f) p.Blend(x, y, Color.Lerp(Gold, GoldPale, 1f - fromC), line);
                            if (thin > 0f) p.Blend(x, y, Gold, thin);
                        }
                    }
                    DiamondAt(p, w / 2f, cy, 13f, GoldPale, GoldDeep);
                    p.Glow(w / 2f, cy, 30f, Gold, 0.35f);
                    foreach (float off in new[] { 34f, 52f })
                    {
                        p.Disc(w / 2f - off, cy, 2.6f, GoldPale);
                        p.Disc(w / 2f + off, cy, 2.6f, GoldPale);
                    }
                    return p.ToSprite();
                });
            }
        }

        /// <summary>Petite étoile à quatre branches pour les scintillements.</summary>
        public static Sprite Star
        {
            get
            {
                return Cached("spr.star", () =>
                {
                    const int n = 64;
                    var p = new Paint(n, n, Color.clear);
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            float dx = Mathf.Abs((x + 0.5f) / n * 2f - 1f), dy = Mathf.Abs((y + 0.5f) / n * 2f - 1f);
                            float cross = Mathf.Clamp01(1f - dx * 9f) * Mathf.Clamp01(1f - dy) + Mathf.Clamp01(1f - dy * 9f) * Mathf.Clamp01(1f - dx);
                            float core = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 2.2f);
                            p.Px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(cross * 0.8f + core * core));
                        }
                    return p.ToSprite();
                });
            }
        }

        /// <summary>Disque net (pastilles, ampoules, gemmes).</summary>
        public static Sprite Dot
        {
            get
            {
                return Cached("spr.dot", () =>
                {
                    var p = new Paint(64, 64, Color.clear);
                    p.Disc(32f, 32f, 30f, Color.white, 1.2f);
                    return p.ToSprite();
                });
            }
        }

        /// <summary>Gemme ronde sertie d'or : pour l'attaque, les points de vie, l'énergie.</summary>
        public static Sprite Gem(Color c)
        {
            return Cached("spr.gem." + ColorKey(c), () =>
            {
                const int n = 96;
                var p = new Paint(n, n, Color.clear);
                p.Disc(48f, 47f, 45f, new Color(0f, 0f, 0f, 0.5f), 3f);
                p.Disc(48f, 49f, 44f, GoldDeep);
                p.Disc(48f, 50f, 41f, Gold);
                p.Disc(48f, 48f, 36f, Color.Lerp(c, Ink, 0.55f));
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = x + 0.5f - 48f, dy = y + 0.5f - 48f, d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d > 34f) continue;
                        float t = Mathf.Clamp01((dy + 34f) / 68f);
                        Color g = Color.Lerp(Color.Lerp(c, Ink, 0.45f), Color.Lerp(c, Color.white, 0.25f), t * t);
                        p.Blend(x, y, g, Mathf.Clamp01(34f - d));
                    }
                p.Glow(38f, 66f, 18f, Color.white, 0.45f);
                return p.ToSprite();
            });
        }

        // ------------------------------------------------------------------ le Cœur de pierre fissuré (emblème)

        /// <summary>
        /// Le Cœur de pierre et ses quatre fissures lumineuses, une par champion.
        /// cracks : couleurs des fissures (vide = pierre intacte).
        /// </summary>
        public static Sprite HeartEmblem(Color[] cracks, int size = 512)
        {
            string key = "spr.heart." + size;
            foreach (var c in cracks) key += "." + ColorKey(c);
            return Cached(key, () =>
            {
                int n = size;
                var p = new Paint(n, n, Color.clear);
                float scale = 2.6f / n;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float hx = (x + 0.5f - n / 2f) * scale, hy = (y + 0.5f - n * 0.47f) * scale;
                        float f = HeartField(hx, hy);
                        if (f > 0.02f) continue;
                        float edge = Mathf.Clamp01(-f * 6f);
                        float aa = Mathf.Clamp01((0.02f - f) * 60f);
                        float u = x / (float)n * 6f, v = y / (float)n * 6f;
                        float grain = Paint.Fbm(u, v, 4, 5) - 0.5f;
                        float lit = Mathf.Clamp01(0.55f + hy * 0.35f - hx * 0.15f) * edge + (1f - edge) * 0.9f;
                        Color c = Color.Lerp(Ink, new Color(0.32f, 0.33f, 0.38f), lit * 0.75f + grain * 0.6f);
                        if (edge < 0.25f) c = Color.Lerp(c, new Color(0.55f, 0.56f, 0.62f), (0.25f - edge) * 2.2f * Mathf.Clamp01(hy + 0.6f));
                        c.a = aa;
                        p.Px[y * n + x] = c;
                    }

                // fissures : de l'intérieur vers chacun des quatre bords du cœur
                var rnd = new System.Random(42);
                Vector2 center = new Vector2(n / 2f, n * 0.5f);
                float[] angles = { 130f, 50f, 215f, 320f };
                for (int k = 0; k < cracks.Length && k < 4; k++)
                {
                    Color col = cracks[k];
                    Vector2 pt = center;
                    float ang = angles[k] * Mathf.Deg2Rad;
                    float len = n * 0.36f;
                    int segs = 9;
                    for (int s = 0; s < segs; s++)
                    {
                        float a = ang + (float)(rnd.NextDouble() - 0.5) * 0.9f;
                        Vector2 next = pt + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (len / segs);
                        float w = Mathf.Lerp(n * 0.012f, n * 0.004f, s / (float)segs);
                        p.Line(pt.x, pt.y, next.x, next.y, w * 4f, new Color(col.r, col.g, col.b, 0.18f), true);
                        p.Line(pt.x, pt.y, next.x, next.y, w * 1.6f, new Color(col.r, col.g, col.b, 0.8f), true);
                        p.Line(pt.x, pt.y, next.x, next.y, w * 0.6f, new Color(1f, 1f, 1f, 0.7f), true);
                        if (s == 4)
                        {
                            float b = a + (rnd.NextDouble() > 0.5 ? 0.8f : -0.8f);
                            Vector2 br = next + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * len * 0.22f;
                            p.Line(next.x, next.y, br.x, br.y, w * 1.2f, new Color(col.r, col.g, col.b, 0.6f), true);
                        }
                        pt = next;
                    }
                }
                if (cracks.Length > 0) p.Glow(center.x, center.y, n * 0.06f, Color.white, 0.3f);
                // l'alpha ne doit pas déborder de la silhouette du cœur
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float hx = (x + 0.5f - n / 2f) * scale, hy = (y + 0.5f - n * 0.47f) * scale;
                        float f = HeartField(hx, hy);
                        var c = p.Px[y * n + x];
                        c.a = Mathf.Min(c.a, Mathf.Clamp01((0.02f - f) * 60f));
                        p.Px[y * n + x] = c;
                    }
                return p.ToSprite();
            });
        }

        /// <summary>Champ du cœur : négatif à l'intérieur.</summary>
        public static float HeartField(float x, float y)
        {
            x *= 1.05f; y *= 1.08f;
            float a = x * x + y * y - 1f;
            return a * a * a - x * x * y * y * y;
        }

        // ------------------------------------------------------------------ outils de dessin partagés

        public static float RoundRectDist(float x, float y, float w, float h, float r)
        {
            float qx = Mathf.Abs(x - w / 2f) - (w / 2f - r), qy = Mathf.Abs(y - h / 2f) - (h / 2f - r);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        /// <summary>1 sur la bande située à « at » pixels du bord, d'épaisseur « width ».</summary>
        public static float Band(float d, float at, float width)
        {
            return Mathf.Clamp01(width * 0.5f - Mathf.Abs(d - at) + 0.5f);
        }

        public static void DiamondAt(Paint p, float cx, float cy, float r, Color light, Color dark)
        {
            for (int y = (int)(cy - r - 2); y <= (int)(cy + r + 2); y++)
                for (int x = (int)(cx - r - 2); x <= (int)(cx + r + 2); x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float d = (Mathf.Abs(dx) + Mathf.Abs(dy)) - r;
                    if (d > 1f) continue;
                    // quatre facettes éclairées différemment
                    float shade = dy > 0 ? (dx < 0 ? 1f : 0.75f) : (dx < 0 ? 0.5f : 0.25f);
                    p.Blend(x, y, Color.Lerp(dark, light, shade), Mathf.Clamp01(0.5f - d));
                }
        }

        public static string ColorKey(Color c)
        {
            return ((Color32)c).r + "-" + ((Color32)c).g + "-" + ((Color32)c).b + "-" + ((Color32)c).a;
        }

        public static Color WithAlpha(Color c, float a) { c.a = a; return c; }
    }
}
