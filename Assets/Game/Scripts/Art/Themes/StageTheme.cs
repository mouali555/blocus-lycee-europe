using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation.Art
{
    /// <summary>
    /// Joao — la Scène : plancher de scène usé, murs d'amplis, portique d'éclairage, plateformes d'acier
    /// bordées de néon magenta. Projecteurs qui balaient, égaliseur qui pulse, étincelles, fumée de scène.
    /// </summary>
    public sealed class StageTheme : BoardTheme
    {
        static readonly Color Magenta = new Color(0.92f, 0.23f, 0.6f);
        static readonly Color Amber = new Color(1f, 0.66f, 0.25f);
        static readonly Color Steel = new Color(0.67f, 0.7f, 0.77f);

        public StageTheme()
        {
            Key = "joao";
            Territory = "Scène de Joao";
            Primary = Magenta;
            Accent = Amber;
            AllyGlow = new Color(1f, 0.35f, 0.75f);
            EnemyGlow = new Color(1f, 0.3f, 0.15f);
            Ink = new Color(0.98f, 0.95f, 0.97f);
            ButtonFill = new Color(0.36f, 0.08f, 0.22f);
            NumberFace = Kit.Face.Tech;
            Window = WindowShape.Rounded;
        }

        static readonly Vector2[] Speakers = { new Vector2(-805f, 120f), new Vector2(-805f, -335f), new Vector2(805f, 345f) };

        protected override void PaintBackground()
        {
            // 1. plancher de scène : lames de bois sombre, usées, avec du scotch de repérage
            Each((x, y, c) =>
            {
                const float plank = 62f;
                float yy = y + 2000f;
                int row = Mathf.FloorToInt(yy / plank);
                float ly = yy - row * plank;
                float len = 520f + Hash(row, 1f) * 300f;
                float xx = x + 3000f + Hash(row, 2f) * 400f;
                float lx = Mathf.Repeat(xx, len);
                float grain = Paint.Fbm(x * 0.0025f + row * 3.1f, y * 0.06f, 4, 13);
                float streak = Paint.Fbm(x * 0.001f, y * 0.25f + row, 2, 19);
                Color wood = Color.Lerp(new Color(0.07f, 0.045f, 0.035f), new Color(0.2f, 0.12f, 0.08f), grain * 0.9f + streak * 0.3f - 0.1f);
                float wear = Mathf.Clamp01(1f - Mathf.Abs(x) / 900f) * Paint.Fbm(x * 0.01f, y * 0.01f, 2, 33);
                wood = Color.Lerp(wood, new Color(0.24f, 0.18f, 0.14f), wear * 0.25f);
                float seam = Mathf.Min(ly, plank - ly);
                if (seam < 2f) wood *= 0.35f;
                if (lx < 2f || len - lx < 2f) wood *= 0.4f;
                wood.a = 1f;
                return wood;
            });
            foreach (var t in new[] { new Vector2(-300f, -230f), new Vector2(360f, -250f), new Vector2(0f, 420f) })
            {
                Line(t.x - 30f, t.y - 30f, t.x + 30f, t.y + 30f, 10f, new Color(0.95f, 0.3f, 0.6f, 0.35f));
                Line(t.x - 30f, t.y + 30f, t.x + 30f, t.y - 30f, 10f, new Color(0.95f, 0.3f, 0.6f, 0.35f));
            }

            // 2. murs d'amplis à gauche et à droite
            Each((x, y, c) =>
            {
                bool left = x < -640f, right = x > 640f;
                if (!left && !right) return c;
                float edge = left ? -640f - x : x - 640f;
                float tolex = Paint.Noise(x * 0.5f, y * 0.5f, 3) * 0.04f + Paint.Fbm(x * 0.02f, y * 0.02f, 2, 8) * 0.05f;
                Color cab = new Color(0.035f + tolex, 0.035f + tolex, 0.04f + tolex);
                if (edge < 10f) cab = Color.Lerp(Steel * 0.6f, Steel * 0.25f, edge / 10f);         // coin métallique
                float yy = Mathf.Repeat(y + 540f, 360f);
                if (yy < 6f) cab = Steel * 0.3f;                                                      // séparation entre caissons
                cab.a = 1f;
                return cab;
            });
            foreach (var s in Speakers)
            {
                Each((x, y, c) =>
                {
                    float dx = x - s.x, dy = y - s.y, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 118f) return c;
                    if (d > 106f) return Color.Lerp(Steel * 0.5f, Steel * 0.15f, (d - 106f) / 12f);    // anneau de fixation
                    float cone = d / 106f;
                    float lit = Mathf.Clamp01(0.5f + (dx * -0.4f + dy * 0.6f) / 106f);
                    Color k = Color.Lerp(new Color(0.02f, 0.02f, 0.025f), new Color(0.14f, 0.14f, 0.16f), lit * (0.4f + cone * 0.6f));
                    if (d < 30f) k = Color.Lerp(new Color(0.2f, 0.2f, 0.22f), new Color(0.05f, 0.05f, 0.06f), d / 30f);  // dôme central
                    // grille de protection
                    float gx = Mathf.Repeat(x, 7f), gy = Mathf.Repeat(y, 7f);
                    if (gx < 1.2f || gy < 1.2f) k = Color.Lerp(k, Steel * 0.35f, 0.5f);
                    k.a = 1f;
                    return k;
                });
            }

            // 3. plateformes d'acier larmé bordées de néon
            Each((x, y, c) =>
            {
                float rowY;
                float d = LaneDist(x, y, out rowY);
                if (d > 22f) return c;
                if (d > 0f) return Color.Lerp(c, Color.black, 0.55f * (1f - d / 22f));
                // motif de tôle larmée : petites barrettes en chevrons
                float u = x / 26f, v = y / 26f;
                float cu = Mathf.Repeat(u, 1f) - 0.5f, cv = Mathf.Repeat(v, 1f) - 0.5f;
                bool flip = ((Mathf.FloorToInt(u) + Mathf.FloorToInt(v)) & 1) == 0;
                float ax = flip ? (cu + cv) : (cu - cv), ay = flip ? (cu - cv) : (cu + cv);
                float bar = Mathf.Clamp01(1f - (Mathf.Abs(ax) * 5f + Mathf.Abs(ay) * 1.4f));
                float brushed = Paint.Fbm(x * 0.004f, y * 0.08f, 2, 71);
                Color plate = Color.Lerp(new Color(0.08f, 0.085f, 0.1f), new Color(0.16f, 0.17f, 0.2f), brushed);
                plate = Color.Lerp(plate, new Color(0.26f, 0.27f, 0.31f), bar * 0.7f);
                if (d > -4f) plate = Color.Lerp(plate, Steel * 0.7f, 0.6f);
                plate.a = 1f;
                return plate;
            });
            foreach (float ry in new[] { PlayerRowY, BotRowY })
            {
                float top = ry + LaneHalfH - 9f, bot = ry - LaneHalfH + 9f;
                foreach (float yy in new[] { top, bot })
                {
                    Line(-LaneHalfW + 20f, yy, LaneHalfW - 20f, yy, 22f, Kit.WithAlpha(Magenta, 0.25f), true);
                    Line(-LaneHalfW + 20f, yy, LaneHalfW - 20f, yy, 5f, Kit.WithAlpha(Magenta, 0.9f), true);
                    Line(-LaneHalfW + 20f, yy, LaneHalfW - 20f, yy, 1.5f, new Color(1f, 0.85f, 0.95f, 0.9f), true);
                }
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sy in new[] { -1f, 1f })
                    {
                        Disc(sx * (LaneHalfW - 12f), ry + sy * (LaneHalfH - 12f), 6f, Steel * 0.8f);
                        Disc(sx * (LaneHalfW - 12f) - 1.5f, ry + sy * (LaneHalfH - 12f) + 1.5f, 2.5f, Color.white * 0.9f);
                    }
            }

            // 4. estrades (praticables) sous les Cœurs et la pioche
            Dais(BotHeart.x, BotHeart.y - 95f, 150f, new Color(0.14f, 0.14f, 0.16f), new Color(0.1f, 0.1f, 0.12f), Kit.WithAlpha(Magenta, 0.9f));
            Dais(PlayerHeart.x, PlayerHeart.y - 95f, 150f, new Color(0.14f, 0.14f, 0.16f), new Color(0.1f, 0.1f, 0.12f), Kit.WithAlpha(Magenta, 0.9f));
            Dais(Deck.x, Deck.y - 75f, 110f, new Color(0.12f, 0.12f, 0.14f), new Color(0.08f, 0.08f, 0.1f), Kit.WithAlpha(Amber, 0.8f));

            // 5. portique d'éclairage en haut
            Each((x, y, c) =>
            {
                float d1 = Mathf.Abs(y - 512f), d2 = Mathf.Abs(y - 448f);
                float bar = Mathf.Min(d1, d2);
                if (bar < 7f) { Color s = Color.Lerp(Steel * 0.55f, Steel * 0.2f, bar / 7f); s.a = 1f; return s; }
                if (y > 448f && y < 512f)
                {
                    float lx = Mathf.Repeat(x, 64f);
                    float diag = Mathf.Abs(lx - (y - 448f)) ;
                    if (diag < 3f) { Color s = Steel * 0.4f; s.a = 1f; return s; }
                    return Color.Lerp(c, Color.black, 0.6f);
                }
                return c;
            });
            foreach (float sx in new[] { -480f, 0f, 480f })
            {
                Disc(sx, 430f, 34f, new Color(0.06f, 0.06f, 0.07f));
                Ring(sx, 430f, 32f, 3f, Steel * 0.5f);
                Disc(sx, 418f, 18f, new Color(1f, 0.9f, 0.75f, 0.9f));
            }

            // 6. éclairage de scène
            Glow(-350f, 140f, 800f, Magenta, 0.2f);
            Glow(400f, 60f, 700f, Amber, 0.14f);
            Glow(0f, -560f, 900f, new Color(1f, 0.55f, 0.2f), 0.18f);
            foreach (float sx in new[] { -480f, 0f, 480f }) Glow(sx, 418f, 90f, new Color(1f, 0.9f, 0.7f), 0.6f);
            Vignette(0.9f, 0.5f);
        }

        // ------------------------------------------------------------------ cadres

        protected override Color FramePixel(float u, float v)
        {
            float od = OuterDist(u, v);
            if (od > 0.5f) return Color.clear;
            if (WindowDist(u, v) < 0f) return new Color(0.02f, 0.02f, 0.02f, 1f);
            float brushed = Paint.Fbm(u * 0.01f, v * 0.5f, 3, 12);
            Color c = Color.Lerp(new Color(0.2f, 0.21f, 0.24f), new Color(0.42f, 0.44f, 0.5f), brushed * 0.7f + v / SlotH * 0.4f);
            if (od > -2.5f) c = Color.Lerp(c, v > SlotH * 0.5f ? Steel : new Color(0.05f, 0.05f, 0.06f), 0.6f);
            if (v > 30f && v < 56f && u > 8f && u < SlotW - 8f)
            {
                c = new Color(0.04f, 0.035f, 0.045f);
                if (v < 32f) c = Color.Lerp(c, Magenta, 0.9f);
            }
            float rim = WindowRim(u, v, 3f);
            c = Color.Lerp(c, Color.Lerp(Magenta, Color.white, 0.35f), rim);
            float halo = Mathf.Clamp01(1f - Mathf.Abs(WindowDist(u, v) - 5f) / 6f) * 0.35f;
            c = Color.Lerp(c, Magenta, halo);
            c.a = Mathf.Clamp01(0.5f - od);
            return c;
        }

        protected override Color EmptyPixel(float u, float v)
        {
            float od = OuterDist(u, v);
            if (od > 0.5f) return Color.clear;
            Color c = new Color(0f, 0f, 0f, 0.35f);
            float rim = Kit.Band(-od, 4f, 2f);
            float dash = Mathf.Repeat((u + v) / 14f, 1f) < 0.55f ? 1f : 0f;
            c = Color.Lerp(c, Kit.WithAlpha(Magenta, 0.65f), rim * dash);
            return c;
        }

        protected override void FrameOrnaments(Paint p, int s, bool empty)
        {
            if (empty) return;
            foreach (var r in new[] { new Vector2(10f, 10f), new Vector2(SlotW - 10f, 10f), new Vector2(10f, SlotH - 10f), new Vector2(SlotW - 10f, SlotH - 10f) })
            {
                p.Disc(r.x * s, r.y * s, 4f * s, new Color(0.15f, 0.15f, 0.17f));
                p.Disc(r.x * s, r.y * s, 3f * s, Steel);
                p.Disc((r.x - 1f) * s, (r.y + 1f) * s, 1.2f * s, Color.white);
            }
        }

        // ------------------------------------------------------------------ décor vivant

        public override void Decorate(RectTransform back, RectTransform front)
        {
            Mist(back, new Vector2(0f, -200f), new Vector2(2100f, 700f), new Color(0.95f, 0.5f, 0.8f, 0.07f), new Vector2(0.01f, 0f));

            // néons des plateformes, qui grésillent de temps en temps
            foreach (float ry in new[] { PlayerRowY, BotRowY })
                foreach (float off in new[] { LaneHalfH - 9f, -LaneHalfH + 9f })
                {
                    var n = Light(back, "Néon", new Vector2(0f, ry + off), new Vector2(1160f, 60f), Kit.WithAlpha(Magenta, 0.35f));
                    var f = n.gameObject.AddComponent<Flicker>(); f.min = 0.75f; f.neonDropouts = true;
                }

            // projecteurs qui balaient la scène
            Color[] cols = { new Color(1f, 0.35f, 0.75f, 0.11f), new Color(1f, 0.85f, 0.6f, 0.08f), new Color(1f, 0.6f, 0.25f, 0.1f) };
            float[] xs = { -480f, 0f, 480f };
            for (int i = 0; i < 3; i++)
            {
                var b = Beam(front, "Projecteur", new Vector2(xs[i], 420f), 1150f, 380f, cols[i], (i - 1) * 10f);
                var s = Sway.On(b); s.angle = 22f; s.angleSpeed = 0.35f + i * 0.08f; s.phase = i * 2.1f; s.alphaMin = 0.6f; s.alphaMax = 1f; s.alphaSpeed = 1.3f;
                var lens = Light(front, "Lentille", new Vector2(xs[i], 418f), new Vector2(110f, 110f), new Color(1f, 0.9f, 0.75f, 0.5f));
                lens.gameObject.AddComponent<Flicker>().min = 0.8f;
            }

            // égaliseur le long du bas de la scène
            var eq = Ui.Rect("Égaliseur", back, new Vector2(1920f, 60f), new Vector2(0f, -540f)).gameObject.AddComponent<Equalizer>();
            eq.color = Magenta;

            // étincelles qui montent
            var sparks = Drift.Create(front, "Étincelles", Ui.SoftCircle, 28, new Vector2(1920f, 1080f), new Vector2(0f, 45f),
                                      new Vector2(2f, 5f), Amber, new Color(1f, 0.9f, 0.6f), 0.75f);
            sparks.twinkle = 4f; sparks.wobble = 25f;
            var dust = Drift.Create(front, "Poussière", Ui.SoftCircle, 30, new Vector2(1920f, 1080f), new Vector2(4f, 6f),
                                    new Vector2(2f, 5f), new Color(1f, 0.8f, 0.95f), Color.white, 0.3f);
        }
    }

    /// <summary>Barres d'égaliseur qui dansent sur un tempo d'environ 120 battements par minute.</summary>
    public class Equalizer : MonoBehaviour
    {
        public Color color = Color.magenta;
        public int bars = 64;
        public float maxHeight = 54f;
        readonly List<RectTransform> list = new List<RectTransform>();
        readonly List<Image> images = new List<Image>();

        void Start()
        {
            var rt = (RectTransform)transform;
            float w = rt.sizeDelta.x / bars;
            for (int i = 0; i < bars; i++)
            {
                var img = Ui.Image("Barre", transform, new Vector2(w - 6f, 10f), new Vector2(-rt.sizeDelta.x / 2f + w * (i + 0.5f), -rt.sizeDelta.y / 2f), color);
                img.rectTransform.pivot = new Vector2(0.5f, 0f);
                list.Add(img.rectTransform);
                images.Add(img);
            }
        }

        void Update()
        {
            float t = Time.unscaledTime;
            float beat = Mathf.Pow(1f - Mathf.Repeat(t * 2f, 1f), 3f);
            for (int i = 0; i < list.Count; i++)
            {
                float band = i / (float)list.Count;
                float bass = (1f - band) * beat;
                float n = Mathf.PerlinNoise(i * 0.35f, t * 3f);
                float h = Mathf.Clamp01(0.15f + n * 0.6f + bass * 0.6f) * maxHeight;
                list[i].sizeDelta = new Vector2(list[i].sizeDelta.x, h);
                var c = Color.Lerp(color, new Color(1f, 0.75f, 0.35f), h / maxHeight);
                c.a = 0.45f;
                images[i].color = c;
            }
        }
    }
}
