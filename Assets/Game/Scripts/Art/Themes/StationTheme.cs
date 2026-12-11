using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation.Art
{
    /// <summary>
    /// Johann — la Station : panneaux de métal sombre, circuits lumineux, sol quadrillé en perspective,
    /// plateformes de verre technique. Pluie de données, ligne de scan, impulsions dans les circuits, glitchs.
    /// </summary>
    public sealed class StationTheme : BoardTheme
    {
        static readonly Color Cyan = new Color(0.2f, 0.85f, 0.95f);
        static readonly Color Violet = new Color(0.72f, 0.3f, 1f);
        static readonly Color Pink = new Color(1f, 0.25f, 0.6f);

        public StationTheme()
        {
            Key = "johann";
            Territory = "Station de Johann";
            Primary = Cyan;
            Accent = Violet;
            AllyGlow = new Color(0.25f, 0.9f, 1f);
            EnemyGlow = new Color(1f, 0.25f, 0.45f);
            Ink = new Color(0.88f, 0.97f, 1f);
            ButtonFill = new Color(0.05f, 0.18f, 0.26f);
            NumberFace = Kit.Face.Tech;
            Window = WindowShape.Chamfer;
        }

        /// <summary>Les pistes de circuit : toujours les mêmes (graine fixe), pour que le décor animé suive le fond.</summary>
        static List<Vector2[]> Traces()
        {
            var list = new List<Vector2[]>();
            var rnd = new System.Random(1337);
            Vector2[] dirs = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
            for (int t = 0; t < 34; t++)
            {
                var pts = new List<Vector2>();
                // les circuits partent des bords et du haut, en évitant le cœur du plateau
                Vector2 p = new Vector2(Mathf.Round(((float)rnd.NextDouble() * 1900f - 950f) / 40f) * 40f, Mathf.Round(((float)rnd.NextDouble() * 1060f - 530f) / 40f) * 40f);
                if (Mathf.Abs(p.x) < 560f && p.y > -170f && p.y < 420f) p.x = Mathf.Sign(p.x + 0.01f) * (600f + (float)rnd.NextDouble() * 300f);
                pts.Add(p);
                Vector2 dir = dirs[rnd.Next(4)];
                int steps = 3 + rnd.Next(5);
                for (int s = 0; s < steps; s++)
                {
                    if (rnd.NextDouble() < 0.45) dir = dirs[rnd.Next(4)];
                    p += dir * (40f * (1 + rnd.Next(3)));
                    if (Mathf.Abs(p.x) < 545f && p.y > -150f && p.y < 420f) break;
                    pts.Add(p);
                }
                if (pts.Count >= 2) list.Add(pts.ToArray());
            }
            return list;
        }

        protected override void PaintBackground()
        {
            // 1. panneaux de métal sombre, biseautés, certains grillagés en hexagones, d'autres à fentes
            Each((x, y, c) =>
            {
                const float pw = 240f, ph = 160f;
                float gx = Mathf.Floor((x + 3000f) / pw), gy = Mathf.Floor((y + 3000f) / ph);
                float lx = (x + 3000f) - gx * pw, ly = (y + 3000f) - gy * ph;
                float id = Hash(gx, gy);
                float brushed = Paint.Fbm(x * 0.003f, y * 0.05f, 2, 3);
                Color m = Color.Lerp(new Color(0.025f, 0.035f, 0.06f), new Color(0.06f, 0.075f, 0.11f), id * 0.6f + brushed * 0.5f);
                float edge = Mathf.Min(Mathf.Min(lx, pw - lx), Mathf.Min(ly, ph - ly));
                if (edge < 2f) m = new Color(0.01f, 0.01f, 0.02f);
                else if (edge < 4f) m = Color.Lerp(m, ly > ph * 0.5f || lx < pw * 0.5f ? new Color(0.14f, 0.18f, 0.24f) : new Color(0.01f, 0.01f, 0.02f), 0.6f);
                else if (id > 0.72f)
                {
                    // grille hexagonale
                    float hx = x / 12f, hy = y / 12f * 1.1547f;
                    float row = Mathf.Floor(hy);
                    float ox = ((int)row & 1) == 0 ? 0f : 0.5f;
                    float cx = Mathf.Repeat(hx + ox, 1f) - 0.5f, cy = Mathf.Repeat(hy, 1f) - 0.5f;
                    if (Mathf.Sqrt(cx * cx + cy * cy) < 0.33f) m *= 0.45f;
                }
                else if (id < 0.2f && ly > 40f && ly < ph - 40f && lx > 30f && lx < pw - 30f)
                {
                    if (Mathf.Repeat(ly, 14f) < 5f) m = new Color(0.005f, 0.01f, 0.015f);          // fentes d'aération
                }
                // rivets aux coins
                if ((lx < 14f || pw - lx < 14f) && (ly < 14f || ph - ly < 14f))
                {
                    float rx = (lx < 14f ? lx : pw - lx) - 8f, ry = (ly < 14f ? ly : ph - ly) - 8f;
                    if (rx * rx + ry * ry < 6f) m = new Color(0.2f, 0.25f, 0.32f);
                }
                m.a = 1f;
                return m;
            });

            // 2. sol quadrillé en perspective, en bas
            Each((x, y, c) =>
            {
                const float horizon = -290f;
                if (y > horizon) return c;
                float depth = (horizon - y) / 250f;                    // 0 à l'horizon, 1 en bas
                float z = 1f / Mathf.Max(0.02f, depth);
                float lineZ = Mathf.Abs(Mathf.Repeat(z * 3f, 1f) - 0.5f);
                float xr = x / (100f + depth * 260f);
                float lineX = Mathf.Abs(Mathf.Repeat(xr, 1f) - 0.5f);
                float a = Mathf.Clamp01((0.5f - lineZ) * 10f - 4f) + Mathf.Clamp01((0.5f - lineX) * 20f * Mathf.Max(0.3f, depth) - 9f);
                a = Mathf.Clamp01(a) * Mathf.Clamp01(depth * 1.5f);
                Color g = Color.Lerp(Violet, Pink, depth);
                return Color.Lerp(c * 0.8f, new Color(g.r, g.g, g.b, 1f), a * 0.55f);
            });

            // 3. pistes de circuit
            foreach (var tr in Traces())
            {
                for (int i = 0; i + 1 < tr.Length; i++)
                {
                    Line(tr[i].x, tr[i].y, tr[i + 1].x, tr[i + 1].y, 8f, Kit.WithAlpha(Cyan, 0.06f), true);
                    Line(tr[i].x, tr[i].y, tr[i + 1].x, tr[i + 1].y, 2.2f, Kit.WithAlpha(Cyan, 0.35f), true);
                }
                Ring(tr[0].x, tr[0].y, 6f, 2.5f, Kit.WithAlpha(Cyan, 0.7f), true);
                Disc(tr[tr.Length - 1].x, tr[tr.Length - 1].y, 4.5f, Kit.WithAlpha(Cyan, 0.6f));
            }

            // 4. plateformes de verre technique
            Each((x, y, c) =>
            {
                float rowY;
                float d = LaneDist(x, y, out rowY);
                if (d > 26f) return c;
                if (d > 0f) return Color.Lerp(c, Color.black, 0.6f * (1f - d / 26f));
                Color glass = new Color(0.015f, 0.04f, 0.065f, 1f);
                float gx = Mathf.Abs(Mathf.Repeat(x, 24f) - 12f), gy = Mathf.Abs(Mathf.Repeat(y, 24f) - 12f);
                if (gx > 11.3f || gy > 11.3f) glass = Color.Lerp(glass, Cyan, 0.12f);
                float sheen = Mathf.Clamp01(1f - Mathf.Abs((x * 0.4f + (y - rowY)) - 60f) / 120f) * 0.05f;
                glass += new Color(sheen, sheen, sheen * 1.4f, 0f);
                if (d > -3f) glass = Color.Lerp(glass, Cyan, 0.85f);
                else if (d > -8f) glass = Color.Lerp(glass, Cyan, 0.15f);
                // hachures d'avertissement le long du bord bas
                if (y < rowY - LaneHalfH + 16f && y > rowY - LaneHalfH + 6f && Mathf.Repeat(x + y, 28f) < 12f && Mathf.Abs(x) < LaneHalfW - 60f)
                    glass = Color.Lerp(glass, Violet, 0.6f);
                glass.a = 1f;
                return glass;
            });
            foreach (float ry in new[] { PlayerRowY, BotRowY })
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sy in new[] { -1f, 1f })
                    {
                        float cx = sx * (LaneHalfW + 8f), cy = ry + sy * (LaneHalfH + 8f);
                        Line(cx, cy, cx - sx * 50f, cy, 3f, new Color(0.75f, 1f, 1f));
                        Line(cx, cy, cx, cy - sy * 50f, 3f, new Color(0.75f, 1f, 1f));
                    }

            // 5. plots hexagonaux sous les Cœurs et la pioche
            HexPad(BotHeart.x, BotHeart.y - 95f, 145f);
            HexPad(PlayerHeart.x, PlayerHeart.y - 95f, 145f);
            HexPad(Deck.x, Deck.y - 75f, 105f);

            // 6. bandeau d'interface en haut : graduations
            for (float x = -940f; x <= 940f; x += 20f)
                Line(x, 528f, x, Mathf.Repeat(x, 100f) < 1f ? 512f : 520f, 1.5f, Kit.WithAlpha(Cyan, 0.5f));
            Line(-950f, 530f, 950f, 530f, 1.5f, Kit.WithAlpha(Cyan, 0.6f));

            // 7. éclairage néon
            Glow(-700f, 150f, 700f, Cyan, 0.14f);
            Glow(650f, 300f, 700f, Violet, 0.13f);
            Glow(0f, -560f, 900f, Pink, 0.12f);
            Glow(0f, 135f, 700f, Cyan, 0.06f);
            Vignette(0.9f, 0.5f);
        }

        void HexPad(float x, float y, float r)
        {
            const float squash = 0.42f;
            Each((px, py, c) =>
            {
                float dx = (px - x), dy = (py - y) / squash;
                // hexagone « à plat », écrasé par la perspective
                float ax = Mathf.Abs(dx), ay = Mathf.Abs(dy);
                float hex = Mathf.Max(ax * 0.866f + ay * 0.5f, ay) - r * 0.866f;
                if (hex > 3f) return c;
                if (hex > -3f) return Color.Lerp(c, new Color(Cyan.r, Cyan.g, Cyan.b, 1f), 0.9f * (1f - Mathf.Abs(hex) / 3f));
                Color top = Color.Lerp(new Color(0.03f, 0.06f, 0.1f), new Color(0.08f, 0.13f, 0.2f), Mathf.Clamp01(0.5f + dy / r * 0.5f));
                if (Mathf.Abs(hex + 14f) < 1f) top = Color.Lerp(top, Cyan, 0.5f);
                top.a = 1f;
                return top;
            });
        }

        // ------------------------------------------------------------------ cadres

        static float ChamferDist(float u, float v, float w, float h, float big, float small)
        {
            float rect = Kit.RoundRectDist(u, v, w, h, 0f);
            float c1 = (big - (u + (h - v))) * 0.7071f, c2 = (big - ((w - u) + v)) * 0.7071f;
            float c3 = (small - ((w - u) + (h - v))) * 0.7071f, c4 = (small - (u + v)) * 0.7071f;
            return Mathf.Max(rect, Mathf.Max(Mathf.Max(c1, c2), Mathf.Max(c3, c4)));
        }

        protected override float OuterDist(float u, float v) { return ChamferDist(u, v, SlotW, SlotH, 26f, 10f); }

        protected override Color FramePixel(float u, float v)
        {
            float od = OuterDist(u, v);
            if (od > 0.5f) return Color.clear;
            if (WindowDist(u, v) < 0f) return new Color(0.01f, 0.02f, 0.03f, 1f);
            Color c = Color.Lerp(new Color(0.02f, 0.04f, 0.07f), new Color(0.05f, 0.09f, 0.14f), v / SlotH);
            float gx = Mathf.Abs(Mathf.Repeat(u, 10f) - 5f), gy = Mathf.Abs(Mathf.Repeat(v, 10f) - 5f);
            if (gx > 4.6f || gy > 4.6f) c = Color.Lerp(c, Cyan, 0.07f);
            float sheen = Mathf.Clamp01(1f - Mathf.Abs((u + v) - 150f) / 30f) * 0.08f;
            c += new Color(sheen, sheen, sheen, 0f);
            c = Color.Lerp(c, Cyan, Kit.Band(-od, 1.5f, 2.2f));
            if (v > 30f && v < 56f && u > 8f && u < SlotW - 8f)
            {
                c = new Color(0.01f, 0.015f, 0.03f);
                if (v < 31.5f) c = Violet;
                if (u < 12f) c = Color.Lerp(c, Violet, 0.8f);
            }
            c = Color.Lerp(c, Color.Lerp(Cyan, Color.white, 0.3f), WindowRim(u, v, 2.2f));
            c.a = Mathf.Clamp01(0.5f - od);
            return c;
        }

        protected override Color EmptyPixel(float u, float v)
        {
            float od = OuterDist(u, v);
            if (od > 0.5f) return Color.clear;
            Color c = new Color(0f, 0.02f, 0.04f, 0.35f);
            float cx = Mathf.Min(u, SlotW - u), cy = Mathf.Min(v, SlotH - v);
            if (-od < 2.5f && (cx < 40f && cy < 40f)) c = Kit.WithAlpha(Cyan, 0.8f);
            else if (-od < 1.5f) c = Kit.WithAlpha(Cyan, 0.18f);
            float mx = Mathf.Abs(u - SlotW / 2f), my = Mathf.Abs(v - SlotH / 2f);
            float ring = Mathf.Abs(Mathf.Sqrt(mx * mx + my * my) - 16f);
            if (ring < 1f || (mx < 1f && my < 26f && my > 8f) || (my < 1f && mx < 26f && mx > 8f)) c = Kit.WithAlpha(Cyan, 0.4f);
            return c;
        }

        protected override void FrameOrnaments(Paint p, int s, bool empty)
        {
            if (empty) return;
            // crochets lumineux aux angles coupés
            p.Line(2f * s, (SlotH - 30f) * s, 2f * s, (SlotH - 60f) * s, 2.5f * s, new Color(0.8f, 1f, 1f), true);
            p.Line((SlotW - 2f) * s, 30f * s, (SlotW - 2f) * s, 60f * s, 2.5f * s, new Color(0.8f, 1f, 1f), true);
            for (int i = 0; i < 4; i++) p.RectFill((SlotW - 40f + i * 8f) * s, 34f * s, (SlotW - 36f + i * 8f) * s, 38f * s, Kit.WithAlpha(Cyan, 0.9f));
        }

        // ------------------------------------------------------------------ décor vivant

        public override void Decorate(RectTransform back, RectTransform front)
        {
            // pluie de données sur les côtés
            foreach (float x in new[] { -905f, 905f })
            {
                var rt = Ui.Rect("Pluie de données", back, new Vector2(110f, 1080f), new Vector2(x, 0f));
                var raw = rt.gameObject.AddComponent<RawImage>();
                raw.texture = RainTexture;
                raw.color = Kit.WithAlpha(Cyan, 0.45f);
                raw.raycastTarget = false;
                raw.uvRect = new Rect(x > 0 ? 0.5f : 0f, 0f, 1f, 2f);
                rt.gameObject.AddComponent<UvScroll>().speed = new Vector2(0f, x > 0 ? 0.11f : 0.08f);
            }

            // impulsions qui parcourent les circuits
            int n = 0;
            foreach (var tr in Traces())
            {
                if (n++ % 3 != 0) continue;
                var dot = Light(back, "Impulsion", tr[0], new Vector2(22f, 22f), new Color(0.75f, 1f, 1f, 0.9f));
                var sw = dot.gameObject.AddComponent<Sweep>();
                sw.from = tr[0]; sw.to = tr[1]; sw.duration = Vector2.Distance(tr[0], tr[1]) / 160f; sw.pause = 1.5f + (n % 5) * 0.6f; sw.phase = n * 0.7f;
            }

            // anneaux qui tournent sur les plots des Cœurs
            foreach (var h in new[] { BotHeart, PlayerHeart })
            {
                var ring = Ui.Image("Anneau de plot", back, new Vector2(300f, 126f), h + new Vector2(0f, -95f), Kit.WithAlpha(Cyan, 0.5f), RingSprite);
                var s = Sway.On(ring); s.alphaMin = 0.4f; s.alphaMax = 1f; s.alphaSpeed = 2f; s.scaleAmp = 0.04f; s.scaleSpeed = 2f;
            }

            // ligne de scan qui descend sur tout l'écran
            var scan = Ui.Image("Ligne de scan", front, new Vector2(2200f, 10f), new Vector2(0f, 560f), new Color(0.6f, 1f, 1f, 0.35f), Ui.SoftCircle);
            var ss = scan.gameObject.AddComponent<Sweep>(); ss.from = new Vector2(0f, 560f); ss.to = new Vector2(0f, -560f); ss.duration = 4.5f; ss.pause = 3f;
            var band = Ui.Image("Bande de scan", front, new Vector2(2200f, 160f), new Vector2(0f, 560f), new Color(0.3f, 0.9f, 1f, 0.05f), Ui.SoftCircle);
            var sb = band.gameObject.AddComponent<Sweep>(); sb.from = new Vector2(0f, 600f); sb.to = new Vector2(0f, -520f); sb.duration = 4.5f; sb.pause = 3f;

            // néon rose du sol qui grésille
            var floor = Light(back, "Néon du sol", new Vector2(0f, -300f), new Vector2(2000f, 60f), Kit.WithAlpha(Pink, 0.25f));
            var ff = floor.gameObject.AddComponent<Flicker>(); ff.min = 0.6f; ff.neonDropouts = true;

            // glitchs et particules de données
            var g = Ui.Stretch("Glitchs", front).gameObject.AddComponent<GlitchBlocks>();
            g.colors = new[] { Kit.WithAlpha(Cyan, 0.3f), Kit.WithAlpha(Pink, 0.25f), Kit.WithAlpha(Violet, 0.25f) };
            g.rate = 0.8f;
            var bits = Drift.Create(front, "Particules de données", null, 30, new Vector2(1920f, 1080f), new Vector2(0f, 16f),
                                    new Vector2(2f, 4f), Cyan, Violet, 0.55f);
            bits.twinkle = 5f; bits.wobble = 4f;
        }

        static Texture2D RainTexture
        {
            get
            {
                return Kit.Cached("tex.datarain", () =>
                {
                    const int w = 32, h = 512;
                    var p = new Paint(w, h, Color.clear);
                    var rnd = new System.Random(5);
                    for (int col = 0; col < w / 4; col++)
                    {
                        int y = rnd.Next(h);
                        int len = 60 + rnd.Next(160);
                        for (int k = 0; k < len; k += 6)
                        {
                            float a = 1f - k / (float)len;
                            int yy = (y + k) % h;
                            // petits « caractères » : blocs aléatoires de 3 × 4 pixels
                            for (int gy = 0; gy < 4; gy++)
                                for (int gx = 0; gx < 3; gx++)
                                    if (rnd.NextDouble() < 0.6) p.Px[((yy + gy) % h) * w + col * 4 + gx] = new Color(1f, 1f, 1f, a * (k == 0 ? 1f : 0.7f));
                        }
                    }
                    return p.ToTexture(true, FilterMode.Point);
                });
            }
        }
    }
}
