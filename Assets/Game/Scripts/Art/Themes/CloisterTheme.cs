using UnityEngine;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation.Art
{
    /// <summary>
    /// Arthur — le Cloître : dallage ancien envahi de mousse, arcades gothiques à vitraux,
    /// rosace gravée au centre, bougies, rayons de vitrail et éclats turquoise de Lily.
    /// </summary>
    public sealed class CloisterTheme : BoardTheme
    {
        static readonly Color Turquoise = new Color(0.22f, 0.8f, 0.73f);
        static readonly Color Candle = new Color(1f, 0.72f, 0.36f);
        static readonly Color OldGold = new Color(0.85f, 0.68f, 0.36f);

        public CloisterTheme()
        {
            Key = "arthur";
            Territory = "Cloître d'Arthur";
            Primary = OldGold;
            Accent = Turquoise;
            AllyGlow = new Color(0.35f, 0.95f, 0.8f);
            EnemyGlow = new Color(1f, 0.32f, 0.22f);
            Ink = new Color(0.97f, 0.92f, 0.8f);
            ButtonFill = new Color(0.27f, 0.21f, 0.11f);
            NumberFace = Kit.Face.Heading;
            Window = WindowShape.Arch;
        }

        static readonly float[] CandleX = { -600f, 600f };

        protected override void PaintBackground()
        {
            // 1. le dallage, avec de la mousse dans les joints
            Each((x, y, c) =>
            {
                float mortar, id;
                Color col = Flagstone(x, y, new Color(0.13f, 0.125f, 0.12f), new Color(0.27f, 0.25f, 0.22f), new Color(0.04f, 0.04f, 0.045f), 118f, out mortar, out id);
                float mossMask = Paint.Fbm(x * 0.0035f + 10f, y * 0.0035f, 3, 41);
                float edgeBoost = Mathf.Clamp01((Mathf.Abs(x) - 650f) / 300f) + Mathf.Clamp01((-y - 380f) / 200f);
                float moss = Mathf.Clamp01((mossMask - 0.52f + edgeBoost * 0.15f) * 4f) * (0.35f + mortar * 0.9f);
                moss *= 0.55f + Paint.Noise(x * 0.16f, y * 0.16f, 9) * 0.45f;
                col = Color.Lerp(col, new Color(0.15f, 0.22f, 0.09f), Mathf.Clamp01(moss));
                return col * 0.82f;
            });

            // 2. la rosace gravée au centre, incrustée d'or
            Vector2 c0 = Center;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                float r0 = i % 2 == 0 ? 40f : 80f;
                Line(c0.x + Mathf.Cos(a) * r0, c0.y + Mathf.Sin(a) * r0 * 0.9f, c0.x + Mathf.Cos(a) * 200f, c0.y + Mathf.Sin(a) * 200f * 0.9f, 2f, new Color(0.02f, 0.02f, 0.02f, 0.7f));
                Line(c0.x + Mathf.Cos(a) * r0, c0.y + Mathf.Sin(a) * r0 * 0.9f, c0.x + Mathf.Cos(a) * 200f, c0.y + Mathf.Sin(a) * 200f * 0.9f, 1f, Kit.WithAlpha(OldGold, 0.25f));
            }
            Ring(c0.x, c0.y, 205f, 7f, new Color(0f, 0f, 0f, 0.55f), false, 0.9f);
            Ring(c0.x, c0.y, 205f, 2.4f, Kit.WithAlpha(OldGold, 0.55f), false, 0.9f);
            Ring(c0.x, c0.y, 190f, 1.2f, Kit.WithAlpha(OldGold, 0.35f), false, 0.9f);
            Ring(c0.x, c0.y, 40f, 2f, Kit.WithAlpha(OldGold, 0.5f), false, 0.9f);

            // 3. les rangées, creusées dans la pierre avec un filet d'or
            CarvedLanes(0.62f, Kit.WithAlpha(OldGold, 0.75f), new Color(0.42f, 0.4f, 0.36f));

            // 4. estrades des Cœurs et de la pioche
            Dais(BotHeart.x, BotHeart.y - 95f, 150f, new Color(0.3f, 0.28f, 0.25f), new Color(0.22f, 0.2f, 0.18f), Kit.WithAlpha(OldGold, 0.8f));
            Dais(PlayerHeart.x, PlayerHeart.y - 95f, 150f, new Color(0.3f, 0.28f, 0.25f), new Color(0.22f, 0.2f, 0.18f), Kit.WithAlpha(OldGold, 0.8f));
            Dais(Deck.x, Deck.y - 75f, 110f, new Color(0.26f, 0.24f, 0.22f), new Color(0.18f, 0.17f, 0.15f), Kit.WithAlpha(OldGold, 0.6f));

            // 5. l'arcade gothique en haut, aux vitraux colorés
            PaintArcade();

            // 6. lierre sur les côtés
            var rnd = new System.Random(7);
            foreach (float side in new[] { -1f, 1f })
                for (int v = 0; v < 5; v++)
                {
                    float x = side * (930f - (float)rnd.NextDouble() * 50f), y = -560f;
                    float dir = 0f;
                    while (y < 460f)
                    {
                        dir += ((float)rnd.NextDouble() - 0.5f) * 0.8f - (x * side - 900f) * 0.004f * side * side;
                        float nx = x + Mathf.Sin(dir) * 30f * side, ny = y + 34f;
                        Line(x, y, nx, ny, 3f, new Color(0.08f, 0.11f, 0.05f, 0.95f));
                        for (int k = 0; k < 2; k++)
                        {
                            float lx = nx + ((float)rnd.NextDouble() - 0.5f) * 40f, ly = ny + ((float)rnd.NextDouble() - 0.5f) * 30f;
                            float g = 0.6f + (float)rnd.NextDouble() * 0.5f;
                            Disc(lx, ly, 7f + (float)rnd.NextDouble() * 6f, new Color(0.1f * g, 0.2f * g, 0.07f * g, 0.95f));
                            Disc(lx - 2f, ly + 2f, 3f, new Color(0.2f * g, 0.34f * g, 0.12f * g, 0.8f));
                        }
                        x = nx; y = ny;
                    }
                }

            // 7. bougies (la flamme est animée dans le décor)
            foreach (float cx in CandleX)
            {
                float cy = Center.y - 40f;
                Disc(cx, cy - 4f, 30f, new Color(0.2f, 0.15f, 0.08f, 0.9f));
                Ring(cx, cy - 4f, 26f, 3f, OldGold, false, 0.4f);
                for (float yy = cy; yy < cy + 64f; yy += 1f)
                    Line(cx - 8f, yy, cx + 8f, yy, 1.5f, Color.Lerp(new Color(0.85f, 0.8f, 0.68f), new Color(1f, 0.96f, 0.86f), (yy - cy) / 64f));
                Line(cx + 5f, cy + 60f, cx + 7f, cy + 40f, 4f, new Color(1f, 0.97f, 0.88f));
            }

            // 8. lumière : un halo chaud au centre, la lune froide en haut à droite, vignettage
            Glow(0f, 120f, 1000f, new Color(1f, 0.78f, 0.45f), 0.16f);
            Glow(760f, 560f, 700f, new Color(0.45f, 0.6f, 1f), 0.12f);
            foreach (float cx in CandleX) Glow(cx, Center.y + 30f, 260f, Candle, 0.22f);
            Vignette(0.85f);
        }

        void PaintArcade()
        {
            const float baseY = 405f, spring = 470f, span = 150f, pitch = 240f;
            Each((x, y, c) =>
            {
                if (y < baseY - 14f) return c;
                // corniche sous les arcades
                if (y < baseY) return Color.Lerp(new Color(0.2f, 0.19f, 0.17f), new Color(0.32f, 0.3f, 0.27f), (y - baseY + 14f) / 14f);
                float k = Mathf.Round(x / pitch);
                float lx = x - k * pitch;
                float R = span * 0.62f;
                bool inside = Mathf.Abs(lx) < span / 2f && y > baseY + 8f;
                if (inside && y > spring)
                {
                    float dl = Mathf.Sqrt((lx + span / 2f - R) * (lx + span / 2f - R) + (y - spring) * (y - spring));
                    float dr = Mathf.Sqrt((lx - span / 2f + R) * (lx - span / 2f + R) + (y - spring) * (y - spring));
                    inside = dl < R && dr < R;
                }
                float grain = Paint.Fbm(x * 0.02f, y * 0.02f, 3, 61);
                Color stone = Color.Lerp(new Color(0.11f, 0.105f, 0.1f), new Color(0.2f, 0.19f, 0.17f), grain);
                if (!inside) return stone;
                // vitrail : petites pièces de couleur serties de plomb
                float gx = x / 22f, gy = y / 22f;
                float jx = Mathf.Floor(gx + (Paint.Noise(gx, gy, 5) - 0.5f) * 0.8f), jy = Mathf.Floor(gy + (Paint.Noise(gx, gy, 6) - 0.5f) * 0.8f);
                float h = Hash(jx, jy);
                Color glass = h < 0.25f ? new Color(0.1f, 0.35f, 0.45f) : h < 0.5f ? new Color(0.45f, 0.3f, 0.08f) : h < 0.7f ? new Color(0.35f, 0.08f, 0.15f) : h < 0.85f ? new Color(0.12f, 0.25f, 0.12f) : new Color(0.18f, 0.1f, 0.35f);
                float fx = gx + (Paint.Noise(gx, gy, 5) - 0.5f) * 0.8f, fy = gy + (Paint.Noise(gx, gy, 6) - 0.5f) * 0.8f;
                float lead = Mathf.Min(Mathf.Min(fx - jx, 1f - (fx - jx)), Mathf.Min(fy - jy, 1f - (fy - jy)));
                glass *= 0.45f + 0.35f * (y - baseY) / 140f;
                return lead < 0.07f ? new Color(0.03f, 0.03f, 0.03f) : new Color(glass.r, glass.g, glass.b, 1f);
            });
        }

        // ------------------------------------------------------------------ cadres

        protected override Color FramePixel(float u, float v)
        {
            float od = OuterDist(u, v);
            if (od > 0.5f) return Color.clear;
            float wd = WindowDist(u, v);
            if (wd < 0f) return new Color(0.02f, 0.02f, 0.02f, 1f);
            float grain = Paint.Fbm(u * 0.09f, v * 0.09f, 3, 5);
            Color c = Color.Lerp(new Color(0.17f, 0.16f, 0.15f), new Color(0.33f, 0.31f, 0.28f), grain * 0.8f + v / SlotH * 0.4f);
            if (od > -2.5f) c = Color.Lerp(c, v > SlotH * 0.5f ? new Color(0.5f, 0.47f, 0.42f) : new Color(0.05f, 0.05f, 0.05f), 0.6f);
            c = Color.Lerp(c, OldGold, Kit.Band(-od, 5f, 1.6f));
            // plaque du nom, creusée
            if (v > 30f && v < 56f && u > 10f && u < SlotW - 10f)
            {
                c = Color.Lerp(c, new Color(0.05f, 0.05f, 0.05f), 0.55f);
                if (v < 31.5f || v > 54.5f) c = Color.Lerp(c, OldGold, 0.6f);
            }
            c = Color.Lerp(c, Color.Lerp(OldGold, Color.white, 0.2f), WindowRim(u, v, 3f));
            c.a = Mathf.Clamp01(0.5f - od);
            return c;
        }

        protected override Color EmptyPixel(float u, float v)
        {
            float od = OuterDist(u, v);
            if (od > 0.5f) return Color.clear;
            float wd = WindowDist(u, v);
            Color c = new Color(0f, 0f, 0f, wd < 0f ? 0.32f : 0.18f);
            float rim = Mathf.Clamp01(1.4f - Mathf.Abs(wd + 1f));
            c = Color.Lerp(c, Kit.WithAlpha(OldGold, 0.45f), rim);
            c = Color.Lerp(c, Kit.WithAlpha(OldGold, 0.25f), Kit.Band(-od, 3f, 1.2f));
            return c;
        }

        protected override void FrameOrnaments(Paint p, int s, bool empty)
        {
            if (empty) return;
            Kit.DiamondAt(p, 16f * s, 43f * s, 5f * s, Kit.GoldPale, Kit.GoldDeep);
            Kit.DiamondAt(p, (SlotW - 16f) * s, 43f * s, 5f * s, Kit.GoldPale, Kit.GoldDeep);
        }

        // ------------------------------------------------------------------ décor vivant

        public override void Decorate(RectTransform back, RectTransform front)
        {
            // la rosace respire et tourne lentement
            var rose = Ui.Image("Rosace", back, new Vector2(430f, 390f), Center, Kit.WithAlpha(OldGold, 0.22f), RingSprite);
            var sw = Sway.On(rose); sw.angle = 180f; sw.angleSpeed = 0.02f; sw.alphaMin = 0.35f; sw.alphaMax = 1f; sw.alphaSpeed = 0.8f;
            var roseGlow = Light(back, "Lueur de la rosace", Center, new Vector2(520f, 460f), Kit.WithAlpha(OldGold, 0.12f));
            var sg = Sway.On(roseGlow); sg.alphaMin = 0.4f; sg.alphaMax = 1f; sg.alphaSpeed = 0.8f;

            Mist(back, new Vector2(0f, -330f), new Vector2(2000f, 420f), new Color(0.85f, 0.8f, 0.7f, 0.08f), new Vector2(0.006f, 0f));

            // rayons de vitrail qui tombent des arcades
            Color[] glass = { new Color(1f, 0.78f, 0.4f, 0.09f), new Color(0.3f, 0.95f, 0.85f, 0.07f), new Color(0.95f, 0.4f, 0.5f, 0.06f), new Color(1f, 0.82f, 0.5f, 0.08f) };
            float[] xs = { -720f, -240f, 240f, 720f };
            for (int i = 0; i < xs.Length; i++)
            {
                var b = Beam(front, "Rayon de vitrail", new Vector2(xs[i], 560f), 1150f, 300f, glass[i], xs[i] > 0 ? -14f : 14f);
                var s = Sway.On(b); s.angle = 3f; s.angleSpeed = 0.25f; s.alphaMin = 0.55f; s.alphaMax = 1f; s.alphaSpeed = 0.5f;
            }

            // flammes de bougies
            foreach (float cx in CandleX)
            {
                Vector2 tip = new Vector2(cx + 7f, Center.y + 44f);
                var halo = Light(front, "Halo de bougie", tip, new Vector2(180f, 180f), Kit.WithAlpha(Candle, 0.3f));
                halo.gameObject.AddComponent<Flicker>().min = 0.55f;
                var flame = Light(front, "Flamme", tip + new Vector2(0f, 6f), new Vector2(14f, 30f), new Color(1f, 0.85f, 0.5f, 0.95f));
                flame.gameObject.AddComponent<Flicker>().min = 0.75f;
                var sf = Sway.On(flame); sf.angle = 6f; sf.angleSpeed = 3f;
            }

            // poussière dorée dans la lumière, et quelques éclats de Lily
            var dust = Drift.Create(front, "Poussière", Ui.SoftCircle, 50, new Vector2(1920f, 1080f), new Vector2(6f, 9f),
                                    new Vector2(2f, 6f), new Color(1f, 0.9f, 0.7f), new Color(1f, 0.8f, 0.5f), 0.45f);
            dust.wobble = 18f;
            var lily = Drift.Create(front, "Éclats de Lily", Kit.Star, 12, new Vector2(1500f, 900f), new Vector2(-4f, 12f),
                                    new Vector2(8f, 16f), Turquoise, new Color(0.7f, 1f, 0.95f), 0.5f);
            lily.twinkle = 2f;
        }
    }
}
