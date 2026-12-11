using UnityEngine;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation.Art
{
    /// <summary>
    /// Rami — l'Arcade : moquette de salle d'arcade aux motifs fluo, tapis de billard vert bordés de bois et d'or,
    /// fronton à ampoules qui défilent, étoiles en pixels, lignes de balayage d'écran cathodique.
    /// </summary>
    public sealed class ArcadeTheme : BoardTheme
    {
        static readonly Color Gold = new Color(0.87f, 0.72f, 0.36f);
        static readonly Color Felt = new Color(0.05f, 0.3f, 0.18f);
        static readonly Color Green = new Color(0.25f, 0.85f, 0.5f);
        static readonly Color Carpet = new Color(0.05f, 0.03f, 0.1f);
        static readonly Color[] Fluo = { new Color(0.2f, 0.85f, 0.95f), new Color(0.95f, 0.3f, 0.75f), new Color(0.98f, 0.82f, 0.25f), new Color(0.35f, 0.95f, 0.45f) };

        public ArcadeTheme()
        {
            Key = "rami";
            Territory = "Arcade de Rami";
            Primary = Gold;
            Accent = Green;
            AllyGlow = new Color(0.35f, 1f, 0.55f);
            EnemyGlow = new Color(1f, 0.3f, 0.35f);
            Ink = new Color(1f, 0.95f, 0.8f);
            ButtonFill = new Color(0.06f, 0.3f, 0.18f);
            NumberFace = Kit.Face.Tech;
            Window = WindowShape.Pixel;
        }

        protected override void PaintBackground()
        {
            // 1. moquette d'arcade : motifs fluo répétés (gribouillis, triangles, anneaux, croix)
            Each((x, y, c) =>
            {
                const float cell = 120f;
                float fiber = Paint.Noise(x * 0.6f, y * 0.6f, 4) * 0.035f;
                Color col = new Color(Carpet.r + fiber, Carpet.g + fiber, Carpet.b + fiber * 1.5f, 1f);
                for (int k = 0; k < 2; k++)
                {
                    float ox = k * 60f, oy = k * 45f;
                    float gx = Mathf.Floor((x + 4000f + ox) / cell), gy = Mathf.Floor((y + 4000f + oy) / cell);
                    float h = Hash(gx + k * 31f, gy);
                    float lx = (x + 4000f + ox) - (gx + 0.5f) * cell, ly = (y + 4000f + oy) - (gy + 0.5f) * cell;
                    float rot = Hash(gy, gx + k) * Mathf.PI * 2f;
                    float rx = lx * Mathf.Cos(rot) - ly * Mathf.Sin(rot), ry = lx * Mathf.Sin(rot) + ly * Mathf.Cos(rot);
                    rx += (Hash(gx, gy + 5f) - 0.5f) * 20f;
                    float d;
                    int type = Mathf.FloorToInt(h * 4f);
                    if (type == 0) d = Mathf.Abs(Mathf.Abs(rx) < 30f ? ry - Mathf.Sin(rx * 0.18f) * 9f : 99f) - 2.5f;          // gribouillis
                    else if (type == 1) d = Mathf.Abs(Mathf.Max(Mathf.Abs(rx) * 0.866f + ry * 0.5f, -ry) - 10f) - 2.2f;    // triangle évidé
                    else if (type == 2) d = Mathf.Abs(Mathf.Sqrt(rx * rx + ry * ry) - 11f) - 2.4f;                           // anneau
                    else d = Mathf.Min(Mathf.Max(Mathf.Abs(rx) - 11f, Mathf.Abs(ry) - 2.4f), Mathf.Max(Mathf.Abs(ry) - 11f, Mathf.Abs(rx) - 2.4f)); // croix
                    float a = Mathf.Clamp01(0.5f - d);
                    if (a > 0f)
                    {
                        Color f = Fluo[Mathf.FloorToInt(Hash(gx + 9f, gy + k) * 4f) % 4] * 0.42f;
                        col = Color.Lerp(col, new Color(f.r, f.g, f.b, 1f), a);
                    }
                }
                return col;
            });

            // 2. tapis de billard vert, bordés d'une bande de bois et de clous dorés
            Each((x, y, c) =>
            {
                float rowY;
                float d = LaneDist(x, y, out rowY);
                if (d > 20f) return c;
                if (d > 0f) return Color.Lerp(c, Color.black, 0.6f * (1f - d / 20f));
                if (d > -16f)
                {
                    float t = (-d) / 16f;
                    float wood = Paint.Fbm(x * 0.03f, y * 0.3f, 2, 55);
                    Color w = Color.Lerp(new Color(0.26f, 0.13f, 0.06f), new Color(0.45f, 0.25f, 0.1f), wood);
                    w = Color.Lerp(w, y > rowY ? new Color(0.6f, 0.4f, 0.2f) : new Color(0.12f, 0.06f, 0.03f), Mathf.Abs(t - 0.5f) * 0.6f);
                    if (Mathf.Abs(-d - 3f) < 1f) w = Gold;
                    w.a = 1f;
                    return w;
                }
                float nap = Paint.Noise(x * 0.4f, y * 0.4f, 12) * 0.05f + Paint.Fbm(x * 0.006f, y * 0.006f, 2, 14) * 0.08f;
                float centerLight = Mathf.Clamp01(1f - Mathf.Abs(x) / LaneHalfW) * 0.08f;
                Color felt = new Color(Felt.r + nap, Felt.g + nap + centerLight, Felt.b + nap, 1f);
                if (-d < 26f) felt *= 0.75f + 0.25f * (-d - 16f) / 10f;   // ombre de la bande
                felt.a = 1f;
                return felt;
            });
            foreach (float ry in new[] { PlayerRowY, BotRowY })
                for (float sx = -LaneHalfW + 60f; sx <= LaneHalfW - 59f; sx += 115f)
                    foreach (float sy in new[] { -1f, 1f })
                        Kit.DiamondAt(P, PX(sx), PY(ry + sy * (LaneHalfH - 8f)), 5f * S, new Color(1f, 0.95f, 0.75f), new Color(0.55f, 0.4f, 0.15f));

            // 3. socles en escalier (style pixel) sous les Cœurs et la pioche
            PixelPlinth(BotHeart.x, BotHeart.y - 110f, 280f);
            PixelPlinth(PlayerHeart.x, PlayerHeart.y - 110f, 280f);
            PixelPlinth(Deck.x, Deck.y - 95f, 200f);

            // 4. fronton du haut et soubassement : panneaux sombres prêts pour les ampoules
            Each((x, y, c) =>
            {
                if (y > 488f || y < -508f)
                {
                    float t = y > 0 ? (y - 488f) / 52f : (-508f - y) / 32f;
                    Color panel = Color.Lerp(new Color(0.12f, 0.05f, 0.16f), new Color(0.04f, 0.02f, 0.06f), t);
                    float band = y > 0 ? Mathf.Abs(y - 490f) : Mathf.Abs(y + 510f);
                    if (band < 3f) panel = Gold * 0.9f;
                    panel.a = 1f;
                    return panel;
                }
                return c;
            });

            // 5. chevrons néon qui pointent vers le centre (entre les deux Cœurs)
            for (int i = 0; i < 3; i++)
            {
                float cx = -640f + i * 36f, cy = Center.y;
                Line(cx - 14f, cy + 22f, cx + 8f, cy, 16f, Kit.WithAlpha(Gold, 0.25f), true);
                Line(cx - 14f, cy - 22f, cx + 8f, cy, 16f, Kit.WithAlpha(Gold, 0.25f), true);
                Line(cx - 14f, cy + 22f, cx + 8f, cy, 4f, new Color(1f, 0.9f, 0.6f), false);
                Line(cx - 14f, cy - 22f, cx + 8f, cy, 4f, new Color(1f, 0.9f, 0.6f), false);
            }

            // 6. lumière : lueur verte d'écran au centre, halos dorés
            Glow(0f, 135f, 900f, Green, 0.12f);
            Glow(-760f, 130f, 500f, Gold, 0.12f);
            Glow(700f, -300f, 600f, new Color(0.95f, 0.3f, 0.75f), 0.08f);
            Vignette(0.8f, 0.55f);
        }

        void PixelPlinth(float x, float y, float w)
        {
            // trois marches de pixels bien pleines, arêtes dorées, dessus de feutre vert
            for (int step = 0; step < 3; step++)
            {
                float hw = w * 0.5f - step * 22f, top = y + (step + 1) * 20f, bottom = top - 20f;
                Color face = Color.Lerp(new Color(0.2f, 0.12f, 0.3f), new Color(0.34f, 0.22f, 0.45f), step / 2f);
                P.RectFill(PX(x - hw), PY(bottom), PX(x + hw), PY(top), face);
                P.RectFill(PX(x - hw), PY(top - 4f), PX(x + hw), PY(top), step == 2 ? Gold : Gold * 0.7f);
                P.RectFill(PX(x - hw), PY(bottom), PX(x - hw + 4f), PY(top), new Color(1f, 0.9f, 0.6f, 0.6f));
            }
            P.RectFill(PX(x - w * 0.5f + 70f), PY(y + 60f), PX(x + w * 0.5f - 70f), PY(y + 66f), Felt * 1.6f);
        }

        // ------------------------------------------------------------------ cadres

        static float PixelCornerDist(float u, float v, float w, float h, float stepSize, int steps)
        {
            float rect = Kit.RoundRectDist(u, v, w, h, 0f);
            float cx = Mathf.Min(u, w - u), cy = Mathf.Min(v, h - v);
            int a = Mathf.FloorToInt(cx / stepSize), b = Mathf.FloorToInt(cy / stepSize);
            return a + b < steps ? Mathf.Max(rect, 1f) : rect;
        }

        protected override float OuterDist(float u, float v) { return PixelCornerDist(u, v, SlotW, SlotH, 6f, 3); }

        protected override Color FramePixel(float u, float v)
        {
            float od = OuterDist(u, v);
            if (od > 0f) return Color.clear;
            if (WindowDist(u, v) < 0f) return new Color(0.02f, 0.02f, 0.02f, 1f);
            // tout est quantifié par blocs de 2 pour l'aspect pixel
            float bu = Mathf.Floor(u / 2f), bv = Mathf.Floor(v / 2f);
            float dither = ((int)(bu + bv) & 1) == 0 ? 0.02f : 0f;
            Color c = Color.Lerp(new Color(0.04f, 0.16f, 0.1f), new Color(0.07f, 0.3f, 0.18f), v / SlotH) + new Color(dither, dither, dither, 0f);
            float edge = -od;
            if (edge < 5f)
            {
                // bord doré biseauté façon pixel : clair en haut et à gauche, sombre en bas et à droite
                bool lit = (v > SlotH - 6f) || (u < 6f);
                c = edge < 1.5f ? new Color(0.3f, 0.2f, 0.05f) : (lit ? new Color(1f, 0.9f, 0.55f) : new Color(0.62f, 0.45f, 0.18f));
            }
            if (v > 30f && v < 56f && u > 8f && u < SlotW - 8f)
            {
                c = new Color(0.03f, 0.03f, 0.05f);
                if (v < 32f || v > 54f || u < 10f || u > SlotW - 10f) c = Gold;
            }
            float wd = WindowDist(u, v);
            if (wd >= 0f && wd < 3f) c = wd < 1.5f ? new Color(1f, 0.92f, 0.6f) : new Color(0.55f, 0.4f, 0.15f);
            c.a = 1f;
            return c;
        }

        protected override Color EmptyPixel(float u, float v)
        {
            float od = OuterDist(u, v);
            if (od > 0f) return Color.clear;
            Color c = new Color(0f, 0f, 0f, 0.3f);
            // équerres en pixels aux quatre coins
            float cx = Mathf.Min(u, SlotW - u), cy = Mathf.Min(v, SlotH - v);
            bool bracket = (-od < 3f) && (cx < 34f && cy < 34f);
            if (bracket) c = Kit.WithAlpha(Gold, 0.8f);
            // petit « + » au centre, comme sur un écran de sélection
            float mx = Mathf.Abs(u - SlotW / 2f), my = Mathf.Abs(v - SlotH / 2f);
            if ((mx < 2f && my < 12f) || (my < 2f && mx < 12f)) c = Kit.WithAlpha(Gold, 0.45f);
            return c;
        }

        // ------------------------------------------------------------------ décor vivant

        public override void Decorate(RectTransform back, RectTransform front)
        {
            // ampoules du fronton et du soubassement, qui défilent
            var chase = back.gameObject.AddComponent<Chase>();
            chase.on = new Color(1f, 0.93f, 0.62f, 1f); chase.off = new Color(0.6f, 0.45f, 0.2f, 0.45f);
            chase.speed = 7f; chase.every = 3;
            foreach (float y in new[] { 515f, -525f })
                for (float x = -930f; x <= 931f; x += 40f)
                {
                    var b = Ui.Image("Ampoule", back, new Vector2(15f, 15f), new Vector2(x, y), Color.white, Kit.Dot);
                    chase.bulbs.Add(b);
                }
            var glowTop = Light(back, "Lueur du fronton", new Vector2(0f, 520f), new Vector2(2100f, 90f), Kit.WithAlpha(Gold, 0.18f));
            var sg = Sway.On(glowTop); sg.alphaMin = 0.6f; sg.alphaMax = 1f; sg.alphaSpeed = 3f;

            // chevrons néon qui clignotent
            var chev = Light(back, "Lueur des chevrons", new Vector2(-605f, Center.y), new Vector2(200f, 120f), Kit.WithAlpha(Gold, 0.3f));
            var cf = chev.gameObject.AddComponent<Flicker>(); cf.min = 0.5f; cf.neonDropouts = true;

            // reflet lumineux qui traverse les tapis
            foreach (float ry in new[] { PlayerRowY, BotRowY })
            {
                var shine = Ui.Image("Reflet du tapis", back, new Vector2(160f, 230f), new Vector2(-600f, ry), new Color(0.6f, 1f, 0.75f, 0.06f), Ui.SoftCircle);
                var sw = shine.gameObject.AddComponent<Sweep>();
                sw.from = new Vector2(-560f, ry); sw.to = new Vector2(560f, ry); sw.duration = 2.6f; sw.pause = 5f; sw.phase = ry * 0.01f;
            }

            // étoiles en pixels et pièces qui scintillent
            var stars = Drift.Create(front, "Pixels", null, 40, new Vector2(1920f, 1080f), new Vector2(0f, -8f),
                                     new Vector2(4f, 8f), new Color(1f, 0.85f, 0.4f), new Color(0.4f, 1f, 0.6f), 0.55f);
            stars.snapToPixels = true; stars.twinkle = 4f; stars.wobble = 0f;
            var coins = Drift.Create(front, "Scintillements", Kit.Star, 8, new Vector2(1800f, 1000f), new Vector2(0f, 4f),
                                     new Vector2(14f, 26f), new Color(1f, 0.9f, 0.5f), Color.white, 0.6f);
            coins.twinkle = 2.5f;

            // lignes de balayage d'écran cathodique, sur tout le plateau
            var scan = Ui.Stretch("Lignes de balayage", front).gameObject.AddComponent<RawImage>();
            scan.texture = ScanlineTexture;
            scan.color = new Color(0f, 0f, 0f, 0.22f);
            scan.raycastTarget = false;
            scan.uvRect = new Rect(0f, 0f, 1f, 1080f / 4f);
            scan.gameObject.AddComponent<UvScroll>().speed = new Vector2(0f, 0.4f);
        }

        static Texture2D ScanlineTexture
        {
            get
            {
                return Kit.Cached("tex.scanline", () =>
                {
                    var p = new Paint(1, 4, Color.clear);
                    p.Px[0] = new Color(1f, 1f, 1f, 1f);
                    p.Px[1] = new Color(1f, 1f, 1f, 0.4f);
                    return p.ToTexture(true, FilterMode.Point);
                });
            }
        }
    }
}
