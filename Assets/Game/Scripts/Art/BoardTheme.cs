using System;
using System.Collections.Generic;
using ArthurCoeurDePierre;
using UnityEngine;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation.Art
{
    /// <summary>
    /// Un plateau de jeu complet : fond peint, cases, cadres d'unités, couleurs et décor animé.
    /// Chaque champion a le sien (voir BoardThemes). Le fond est « cuit » en PNG dans Resources/Boards
    /// par le menu Le Cœur de Pierre > Peindre les plateaux ; sans PNG, il est peint au lancement.
    /// </summary>
    public abstract class BoardTheme
    {
        // ------------------------------------------------------------------ identité

        public string Key = "pierre";
        public string Territory = "";
        public Color Primary = Kit.Gold;          // couleur maîtresse du monde
        public Color Accent = Kit.Moon;           // seconde couleur, lumières
        public Color AllyGlow = new Color(0.35f, 0.9f, 0.6f);   // lueur sous les unités du joueur
        public Color EnemyGlow = new Color(1f, 0.28f, 0.2f);    // lueur sous les unités adverses
        public Color Ink = new Color(0.97f, 0.93f, 0.85f);      // couleur des textes
        public Color ButtonFill = new Color(0.32f, 0.22f, 0.12f);
        public Kit.Face NumberFace = Kit.Face.Heading;
        public Kit.Face TitleFace = Kit.Face.Title;
        public WindowShape Window = WindowShape.Rounded;

        public enum WindowShape { Rounded, Arch, Pixel, Chamfer }

        // Disposition commune du plateau (repère 1920 × 1080, origine au centre) : voir BattleController.
        public const float BotRowY = 270f, PlayerRowY = 0f, LaneHalfW = 520f, LaneHalfH = 128f;
        public static readonly Vector2 BotHeart = new Vector2(-760f, 270f), PlayerHeart = new Vector2(-760f, -20f);
        public static readonly Vector2 Deck = new Vector2(830f, -400f), Center = new Vector2(0f, 135f);

        // ------------------------------------------------------------------ fond

        /// <summary>Le fond du plateau, cuit s'il existe, sinon peint maintenant (plus petit).</summary>
        public Sprite Background()
        {
            var baked = Ui.Load("Boards/board_" + Key);
            if (baked != null) return baked;
            return Kit.Cached("board.live." + Key, () => PaintBackgroundSprite(960, 540));
        }

        public Sprite PaintBackgroundSprite(int w, int h)
        {
            return Sprite.Create(PaintBackgroundTexture(w, h), new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        public Texture2D PaintBackgroundTexture(int w, int h)
        {
            P = new Paint(w, h, Color.black);
            S = w / 1920f;
            PaintBackground();
            var tex = P.ToTexture(false, FilterMode.Bilinear, true);
            P = null;
            return tex;
        }

        protected Paint P;
        protected float S;   // pixels par unité de référence

        protected abstract void PaintBackground();

        protected float PX(float x) { return (x + 960f) * S; }
        protected float PY(float y) { return (y + 540f) * S; }

        /// <summary>Appelle f pour chaque pixel avec ses coordonnées de référence (x, y) et sa couleur actuelle.</summary>
        protected void Each(Func<float, float, Color, Color> f)
        {
            int w = P.W, h = P.H;
            float inv = 1f / S;
            for (int y = 0; y < h; y++)
            {
                float ry = (y + 0.5f) * inv - 540f;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    P.Px[i] = f((x + 0.5f) * inv - 960f, ry, P.Px[i]);
                }
            }
        }

        protected void Glow(float x, float y, float radius, Color c, float strength = 1f, bool additive = true)
        {
            P.Glow(PX(x), PY(y), radius * S, c, strength, additive);
        }

        protected void Line(float ax, float ay, float bx, float by, float width, Color c, bool additive = false)
        {
            P.Line(PX(ax), PY(ay), PX(bx), PY(by), Mathf.Max(1f, width * S), c, additive);
        }

        protected void Disc(float x, float y, float r, Color c)
        {
            P.Disc(PX(x), PY(y), r * S, c, Mathf.Max(1f, S * 1.2f));
        }

        /// <summary>Assombrit les bords de l'image.</summary>
        protected void Vignette(float strength, float inner = 0.55f)
        {
            Each((x, y, c) =>
            {
                float dx = x / 960f, dy = y / 540f;
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, 1.45f, d)) * strength;
                return Color.Lerp(c, Color.black, k);
            });
        }

        /// <summary>Cercle (anneau) d'épaisseur donnée, en coordonnées de référence.</summary>
        protected void Ring(float cx, float cy, float r, float width, Color c, bool additive = false, float squash = 1f)
        {
            float pr = (r + width) * S;
            int x0 = Mathf.Max(0, (int)(PX(cx) - pr - 2)), x1 = Mathf.Min(P.W - 1, (int)(PX(cx) + pr + 2));
            int y0 = Mathf.Max(0, (int)(PY(cy) - pr * squash - 2)), y1 = Mathf.Min(P.H - 1, (int)(PY(cy) + pr * squash + 2));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f - PX(cx)) / S, dy = (y + 0.5f - PY(cy)) / S / squash;
                    float d = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r);
                    float a = Mathf.Clamp01((width * 0.5f - d) * S + 0.5f);
                    if (a <= 0f) continue;
                    if (additive) P.Add(x, y, c, a * c.a); else P.Blend(x, y, c, a);
                }
        }

        /// <summary>Dallage de pierre irrégulier (rangées décalées, joints ondulés, grain).</summary>
        protected static Color Flagstone(float x, float y, Color dark, Color light, Color mortarColor, float rowH, out float mortar, out float stoneId)
        {
            float yy = y + 2000f;
            int row = Mathf.FloorToInt(yy / rowH);
            float ly = yy - row * rowH;
            float colW = rowH * (1.3f + Hash(row, 7f) * 0.6f);
            float xx = x + 3000f + Hash(row, 3f) * 300f;
            int col = Mathf.FloorToInt(xx / colW);
            float lx = xx - col * colW;
            float wob = (Paint.Fbm(x * 0.02f, y * 0.02f, 2, 3) - 0.5f) * 7f;
            float edge = Mathf.Min(Mathf.Min(lx, colW - lx), Mathf.Min(ly, rowH - ly)) + wob;
            mortar = 1f - SmoothStep01(1.5f, 5f, edge);
            stoneId = Hash(row, col);
            float grain = Paint.Fbm(x * 0.011f + stoneId * 9f, y * 0.011f, 4, 17);
            float fine = Paint.Noise(x * 0.3f, y * 0.3f, 23);
            Color stone = Color.Lerp(dark, light, Mathf.Clamp01(stoneId * 0.55f + grain * 0.7f - 0.2f));
            stone *= 0.86f + fine * 0.22f;
            float bevel = SmoothStep01(12f, 2f, edge);
            stone = Color.Lerp(stone, ly > rowH * 0.5f ? Color.Lerp(light, Color.white, 0.15f) : Color.Lerp(dark, Color.black, 0.5f), bevel * 0.3f);
            Color c = Color.Lerp(stone, mortarColor, mortar * 0.92f);
            c.a = 1f;
            return c;
        }

        /// <summary>Les deux rangées de cases creusées dans le sol, avec biseau et filet incrusté.</summary>
        protected void CarvedLanes(float darken, Color inlay, Color bevelLight, float inlayAt = 12f)
        {
            Each((x, y, c) =>
            {
                float rowY;
                float d = LaneDist(x, y, out rowY);
                if (d > 18f) return c;
                if (d > 0f) return Color.Lerp(c, Color.black, 0.35f * (1f - d / 18f));          // ombre portée autour
                float depth = Mathf.Clamp01(-d / 30f);
                Color inside = Color.Lerp(c, Color.black, darken * (0.6f + 0.4f * depth));
                if (d > -3f) inside = Color.Lerp(inside, y > rowY ? Color.black : bevelLight, 0.55f);   // biseau
                float line = Kit.Band(-d, inlayAt, 2.2f);
                if (line > 0f) inside = Color.Lerp(inside, inlay, line * inlay.a);
                return inside;
            });
            foreach (float ry in new[] { PlayerRowY, BotRowY })
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sy in new[] { -1f, 1f })
                    {
                        float cx = sx * (LaneHalfW - inlayAt - 2f), cy = ry + sy * (LaneHalfH - inlayAt - 2f);
                        Kit.DiamondAt(P, PX(cx), PY(cy), 9f * S, Color.Lerp(inlay, Color.white, 0.4f), Color.Lerp(inlay, Color.black, 0.5f));
                    }
        }

        /// <summary>Estrade ovale (vue en perspective) sous un Cœur ou la pioche.</summary>
        protected void Dais(float x, float y, float rx, Color top, Color rim, Color ring)
        {
            const float squash = 0.42f;
            Each((px, py, c) =>
            {
                float dx = (px - x) / rx, dyTop = (py - y) / (rx * squash), dySide = (py - (y - 22f)) / (rx * squash);
                float topD = dx * dx + dyTop * dyTop, sideD = dx * dx + dySide * dySide;
                if (topD < 1f)
                {
                    float lit = Mathf.Clamp01(0.6f + (py - y) / (rx * squash) * 0.3f);
                    Color t = Color.Lerp(top * 0.7f, top, lit);
                    t = Color.Lerp(t, rim, SmoothStep01(0.75f, 1f, topD) * 0.6f);
                    t.a = 1f;
                    return Color.Lerp(c, t, Mathf.Clamp01((1f - topD) * rx * 0.3f));
                }
                if (sideD < 1f || (Mathf.Abs(dx) < 1f && py < y && py > y - 22f)) { Color s = rim * 0.55f; s.a = 1f; return s; }
                float shadow = dx * dx + Mathf.Pow((py - (y - 34f)) / (rx * squash * 1.2f), 2f);
                if (shadow < 1.4f) return Color.Lerp(c, Color.black, 0.5f * (1.4f - shadow) / 1.4f);
                return c;
            });
            Ring(x, y, rx * 0.86f, 3f, ring, false, squash);
            Ring(x, y, rx * 0.78f, 1.2f, Kit.WithAlpha(ring, ring.a * 0.6f), false, squash);
        }

        /// <summary>Anneau fin réutilisable (rosaces, auras).</summary>
        public static Sprite RingSprite
        {
            get
            {
                return Kit.Cached("spr.thinring", () =>
                {
                    const int n = 256;
                    var p = new Paint(n, n, Color.clear);
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            float a = Mathf.Clamp01(2.2f - Mathf.Abs(d - 120f)) + Mathf.Clamp01(1.2f - Mathf.Abs(d - 108f)) * 0.6f;
                            float glow = Mathf.Exp(-Mathf.Pow((d - 120f) / 7f, 2f)) * 0.35f;
                            // petites encoches tout autour, comme une rosace gravée
                            float ang = Mathf.Atan2(dy, dx) * 24f / Mathf.PI;
                            float tick = Mathf.Abs(d - 114f) < 5f && Mathf.Abs(ang - Mathf.Round(ang)) < 0.08f ? 0.8f : 0f;
                            p.Px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a + glow + tick));
                        }
                    return p.ToSprite();
                });
            }
        }

        /// <summary>Distance signée au rectangle arrondi des deux rangées de cases (négatif à l'intérieur).</summary>
        protected static float LaneDist(float x, float y, out float rowY)
        {
            float d0 = Kit.RoundRectDist(x + LaneHalfW, y - PlayerRowY + LaneHalfH, LaneHalfW * 2f, LaneHalfH * 2f, 22f);
            float d1 = Kit.RoundRectDist(x + LaneHalfW, y - BotRowY + LaneHalfH, LaneHalfW * 2f, LaneHalfH * 2f, 22f);
            rowY = d0 < d1 ? PlayerRowY : BotRowY;
            return Mathf.Min(d0, d1);
        }

        protected static float SmoothStep01(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        protected static float Hash(float a, float b)
        {
            float h = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        // ------------------------------------------------------------------ cases et cadres d'unités

        public const int SlotW = 170, SlotH = 215;
        // fenêtre du portrait dans la case (repère local, origine en bas à gauche)
        public static readonly Rect WindowRect = new Rect(6f, 58f, 158f, 150f);

        public Sprite UnitFrame { get { return Kit.Cached("frame.unit." + Key, () => PaintFrame(false)); } }
        public Sprite EmptySlot { get { return Kit.Cached("frame.empty." + Key, () => PaintFrame(true)); } }
        public Sprite PortraitWindow { get { return Kit.Cached("frame.window." + Key, PaintWindow); } }

        const int FrameScale = 2;

        /// <summary>Distance signée à la fenêtre du portrait (négatif dedans), coordonnées locales de la case.</summary>
        protected float WindowDist(float u, float v)
        {
            float wx = u - WindowRect.x, wy = v - WindowRect.y, w = WindowRect.width, h = WindowRect.height;
            switch (Window)
            {
                case WindowShape.Arch:
                {
                    const float spring = 70f, R = 84f;
                    float rect = Kit.RoundRectDist(wx, wy, w, h, 2f);
                    if (wy < spring) return rect;
                    float dl = Mathf.Sqrt((wx - R) * (wx - R) + (wy - spring) * (wy - spring)) - R;
                    float dr = Mathf.Sqrt((wx - (w - R)) * (wx - (w - R)) + (wy - spring) * (wy - spring)) - R;
                    return Mathf.Max(rect, Mathf.Max(dl, dr));
                }
                case WindowShape.Pixel:
                {
                    float rect = Kit.RoundRectDist(wx, wy, w, h, 0f);
                    float cx = Mathf.Min(wx, w - wx), cy = Mathf.Min(wy, h - wy);
                    // coins en escalier : trois marches de 8 px
                    int step = Mathf.FloorToInt(cx / 8f), stepY = Mathf.FloorToInt(cy / 8f);
                    bool cut = step + stepY < 3;
                    return cut ? Mathf.Max(rect, 1f) : rect;
                }
                case WindowShape.Chamfer:
                {
                    float rect = Kit.RoundRectDist(wx, wy, w, h, 0f);
                    float c1 = (22f - (wx + (h - wy))) * 0.7071f;   // haut gauche
                    float c2 = (22f - ((w - wx) + wy)) * 0.7071f;   // bas droite
                    float c3 = (8f - ((w - wx) + (h - wy))) * 0.7071f;
                    float c4 = (8f - (wx + wy)) * 0.7071f;
                    return Mathf.Max(rect, Mathf.Max(Mathf.Max(c1, c2), Mathf.Max(c3, c4)));
                }
                default:
                    return Kit.RoundRectDist(wx, wy, w, h, 14f);
            }
        }

        Sprite PaintWindow()
        {
            int w = (int)WindowRect.width * FrameScale, h = (int)WindowRect.height * FrameScale;
            var p = new Paint(w, h, Color.clear);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / FrameScale + WindowRect.x, v = (y + 0.5f) / FrameScale + WindowRect.y;
                    float d = WindowDist(u, v);
                    p.Px[y * w + x] = new Color(1f, 1f, 1f, d < 0f ? 1f : 0f);
                }
            return p.ToSprite();
        }

        Sprite PaintFrame(bool empty)
        {
            int w = SlotW * FrameScale, h = SlotH * FrameScale;
            var p = new Paint(w, h, Color.clear);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / FrameScale, v = (y + 0.5f) / FrameScale;
                    p.Px[y * w + x] = empty ? EmptyPixel(u, v) : FramePixel(u, v);
                }
            FrameOrnaments(p, FrameScale, empty);
            return p.ToSprite();
        }

        /// <summary>Contour extérieur de la case (négatif dedans).</summary>
        protected virtual float OuterDist(float u, float v) { return Kit.RoundRectDist(u, v, SlotW, SlotH, 12f); }

        /// <summary>Matière du cadre d'une unité, à surcharger pour chaque monde.</summary>
        protected abstract Color FramePixel(float u, float v);

        /// <summary>Case vide : l'empreinte où l'on pose une carte.</summary>
        protected abstract Color EmptyPixel(float u, float v);

        /// <summary>Détails ajoutés par-dessus (rivets, ampoules, crochets...). Coordonnées locales × scale.</summary>
        protected virtual void FrameOrnaments(Paint p, int scale, bool empty) { }

        /// <summary>Anneau lumineux autour de la fenêtre du portrait, à épaisseur donnée.</summary>
        protected float WindowRim(float u, float v, float width)
        {
            float d = WindowDist(u, v);
            return Mathf.Clamp01(width - Mathf.Abs(d - width * 0.5f));
        }

        // ------------------------------------------------------------------ décor vivant

        /// <summary>
        /// Ajoute le décor animé. back : derrière les cases (lumières au sol, brume).
        /// front : devant les cases, sous les cartes (rayons, particules). Rester léger : quelques dizaines d'images.
        /// </summary>
        public abstract void Decorate(RectTransform back, RectTransform front);

        protected static Image Light(Transform parent, string name, Vector2 pos, Vector2 size, Color c, float rot = 0f, Sprite sprite = null)
        {
            var img = Ui.Image(name, parent, size, pos, c, sprite != null ? sprite : Ui.SoftCircle);
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
            return img;
        }

        /// <summary>Rayon qui part d'un point haut (pivot en haut) et pend vers le bas.</summary>
        protected static Image Beam(Transform parent, string name, Vector2 top, float length, float width, Color c, float rot)
        {
            var img = Ui.Image(name, parent, new Vector2(width, length), top, c, Kit.Ray);
            img.rectTransform.pivot = new Vector2(0.5f, 1f);
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
            return img;
        }

        /// <summary>Texture de brume raccordable, pour un voile qui défile.</summary>
        protected static Texture2D MistTexture
        {
            get
            {
                return Kit.Cached("tex.mist", () =>
                {
                    const int w = 256, h = 128;
                    var p = new Paint(w, h, Color.clear);
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            float n = Paint.Fbm(x / (float)w * 4f, y / (float)h * 2f, 4, 91, 4);
                            float a = Mathf.Clamp01((n - 0.42f) * 2.2f);
                            p.Px[y * w + x] = new Color(1f, 1f, 1f, a * a);
                        }
                    return p.ToTexture(true);
                });
            }
        }

        protected static RawImage Mist(Transform parent, Vector2 pos, Vector2 size, Color c, Vector2 speed)
        {
            var rt = Ui.Rect("Brume", parent, size, pos);
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = MistTexture;
            img.color = c;
            img.raycastTarget = false;
            img.uvRect = new Rect(UnityEngine.Random.value, 0f, size.x / 900f, 1f);
            rt.gameObject.AddComponent<UvScroll>().speed = speed;
            return img;
        }
    }

    /// <summary>
    /// Le registre des plateaux. Pour un nouveau champion : écrire une classe de thème et l'ajouter ici,
    /// avec la clé du champion (ChampionDef.Key). Sans entrée, il reçoit un plateau de pierre à ses couleurs.
    /// </summary>
    public static class BoardThemes
    {
        static readonly Dictionary<string, Func<BoardTheme>> registry = new Dictionary<string, Func<BoardTheme>>
        {
            { "arthur", () => new CloisterTheme() },
            { "joao", () => new StageTheme() },
            { "rami", () => new ArcadeTheme() },
            { "johann", () => new StationTheme() },
        };

        static readonly Dictionary<string, BoardTheme> made = new Dictionary<string, BoardTheme>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { made.Clear(); }

        public static IEnumerable<string> Keys { get { return registry.Keys; } }

        public static BoardTheme For(ChampionId id) { return For(ChampionCatalog.Get(id)); }

        public static BoardTheme For(ChampionDef def)
        {
            BoardTheme t;
            if (made.TryGetValue(def.Key, out t)) return t;
            Func<BoardTheme> make;
            t = registry.TryGetValue(def.Key, out make) ? make() : new StoneTheme(def);
            made[def.Key] = t;
            return t;
        }

        public static BoardTheme ByKey(string key)
        {
            foreach (var d in ChampionCatalog.All) if (d.Key == key) return For(d);
            return null;
        }
    }
}
