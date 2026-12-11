using UnityEngine;

namespace CoeurDePierre.Presentation.Art
{
    /// <summary>
    /// Le fond du menu principal : la nuit, la lune, un cloître en ruine qui encadre la scène
    /// et un parvis de pierre en perspective. C'est l'image qui fixe l'identité du jeu.
    /// </summary>
    public static class MenuArt
    {
        public static Sprite Background()
        {
            var baked = Ui.Load("Menu/menu_background");
            if (baked != null) return baked;
            return Kit.Cached("menu.live", () =>
            {
                var tex = PaintTexture(960, 540);
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            });
        }

        static float Hash(float a, float b)
        {
            float h = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        public static Texture2D PaintTexture(int w, int h)
        {
            var p = new Paint(w, h, Color.black);
            float s = w / 1920f;
            const float horizon = -170f;

            for (int py = 0; py < h; py++)
            {
                float y = (py + 0.5f) / s - 540f;
                for (int px = 0; px < w; px++)
                {
                    float x = (px + 0.5f) / s - 960f;
                    Color c;
                    if (y > horizon)
                    {
                        // ciel de nuit : indigo profond, nébuleuse discrète, étoiles
                        float t = (y - horizon) / (540f - horizon);
                        c = Color.Lerp(new Color(0.09f, 0.075f, 0.12f), new Color(0.025f, 0.03f, 0.07f), Mathf.Sqrt(t));
                        float neb = Paint.Fbm(x * 0.0018f, y * 0.0025f, 5, 3);
                        float neb2 = Paint.Fbm(x * 0.003f + 7f, y * 0.003f, 4, 8);
                        c += new Color(0.12f, 0.05f, 0.2f) * Mathf.Clamp01((neb - 0.5f) * 2.5f) * 0.6f;
                        c += new Color(0.03f, 0.12f, 0.14f) * Mathf.Clamp01((neb2 - 0.55f) * 3f) * 0.6f;
                        float star = Hash(Mathf.Floor(x / 3f), Mathf.Floor(y / 3f));
                        if (star > 0.9965f) c += Color.white * (star - 0.9965f) / 0.0035f * 0.8f;
                    }
                    else
                    {
                        // parvis de pierre en perspective
                        float depth = (horizon - y) / (540f + horizon);         // 0 à l'horizon, 1 en bas
                        float z = 1f / Mathf.Max(0.04f, depth);
                        float u = x * depth * 0.0022f * 160f, v = z * 60f;
                        float row = Mathf.Floor(v / 60f), lv = v - row * 60f;
                        float off = Hash(row, 2f) * 100f;
                        float colW = 110f + Hash(row, 9f) * 50f;
                        float lu = Mathf.Repeat(u + off, colW);
                        float edge = Mathf.Min(Mathf.Min(lu, colW - lu) * depth * 2.2f, Mathf.Min(lv, 60f - lv) * depth * depth * 3f);
                        float id = Hash(row, Mathf.Floor((u + off) / colW));
                        float grain = Paint.Fbm(u * 0.05f, v * 0.05f, 3, 17);
                        c = Color.Lerp(new Color(0.07f, 0.07f, 0.09f), new Color(0.19f, 0.18f, 0.2f), id * 0.5f + grain * 0.5f);
                        if (edge < 1.2f) c *= 0.35f;
                        c *= Mathf.Lerp(0.45f, 1f, depth);                    // l'horizon se perd dans la brume
                        c = Color.Lerp(c, new Color(0.12f, 0.11f, 0.16f), Mathf.Clamp01(1f - depth * 4f) * 0.8f);
                    }
                    c.a = 1f;
                    p.Px[py * w + px] = c;
                }
            }

            // la lune, voilée, derrière le titre
            p.Glow((0f + 960f) * s, (460f + 540f) * s, 620f * s, new Color(0.55f, 0.62f, 0.95f), 0.32f);
            p.Disc(960f * s, (470f + 540f) * s, 95f * s, new Color(0.85f, 0.88f, 0.95f, 0.22f), 3f);
            p.Glow(960f * s, (470f + 540f) * s, 140f * s, new Color(0.9f, 0.92f, 1f), 0.25f);

            // halo chaud sur le parvis, là où se tiendront les champions
            p.Glow(960f * s, (horizon + 540f) * s, 1100f * s, new Color(1f, 0.7f, 0.4f), 0.16f);

            // un cloître en ruine encadre la scène : piliers et arcs brisés de chaque côté
            foreach (float side in new[] { -1f, 1f })
            {
                Pillar(p, s, side * 900f, 105f, horizon - 40f, 540f);
                Pillar(p, s, side * 650f, 70f, horizon - 10f, 300f);
                Arch(p, s, side * 900f, side * 650f, 300f, 85f);
            }

            // brume au ras du sol
            for (int py = 0; py < h; py++)
            {
                float y = (py + 0.5f) / s - 540f;
                float band = Mathf.Exp(-Mathf.Pow((y - horizon + 20f) / 110f, 2f));
                if (band < 0.01f) continue;
                for (int px = 0; px < w; px++)
                {
                    float x = (px + 0.5f) / s - 960f;
                    float n = Paint.Fbm(x * 0.002f, y * 0.006f, 4, 51);
                    float a = band * Mathf.Clamp01(n * 1.4f - 0.2f) * 0.45f;
                    p.Blend(px, py, new Color(0.55f, 0.55f, 0.7f), a);
                }
            }

            // vignettage
            for (int py = 0; py < h; py++)
                for (int px = 0; px < w; px++)
                {
                    float dx = (px + 0.5f) / w * 2f - 1f, dy = (py + 0.5f) / h * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx * 0.7f + dy * dy);
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1.5f, d)) * 0.9f;
                    var c = p.Px[py * w + px];
                    p.Px[py * w + px] = Color.Lerp(c, Color.black, k);
                }
            return p.ToTexture(false, FilterMode.Bilinear, true);
        }

        /// <summary>Pilier de pierre sombre éclairé par la lune sur sa tranche intérieure.</summary>
        static void Pillar(Paint p, float s, float cx, float width, float bottom, float top)
        {
            int x0 = Mathf.Max(0, (int)((cx - width / 2f + 960f) * s)), x1 = Mathf.Min(p.W - 1, (int)((cx + width / 2f + 960f) * s));
            int y0 = Mathf.Max(0, (int)((bottom + 540f) * s)), y1 = Mathf.Min(p.H - 1, (int)((top + 540f) * s));
            for (int py = y0; py <= y1; py++)
                for (int px = x0; px <= x1; px++)
                {
                    float lx = ((px + 0.5f) / s - 960f - cx) / width;       // -0.5 .. 0.5
                    float y = (py + 0.5f) / s - 540f;
                    float inner = cx < 0 ? lx + 0.5f : 0.5f - lx;          // 1 côté centre de l'écran
                    float grain = Paint.Fbm(px / s * 0.03f, py / s * 0.01f, 3, 77);
                    Color c = Color.Lerp(new Color(0.03f, 0.03f, 0.045f), new Color(0.1f, 0.1f, 0.13f), grain * 0.7f);
                    c = Color.Lerp(c, new Color(0.35f, 0.38f, 0.5f), Mathf.Pow(Mathf.Clamp01(inner), 6f) * 0.7f);
                    float course = Mathf.Repeat(y, 90f);
                    if (course < 3f) c *= 0.5f;                              // assises de pierre
                    // cannelures
                    if (Mathf.Abs(Mathf.Repeat(lx * 6f, 1f) - 0.5f) < 0.08f) c *= 0.75f;
                    c.a = 1f;
                    p.Px[py * p.W + px] = c;
                }
        }

        /// <summary>Arc brisé (gothique) qui relie deux piliers.</summary>
        static void Arch(Paint p, float s, float xa, float xb, float spring, float thickness)
        {
            float left = Mathf.Min(xa, xb), right = Mathf.Max(xa, xb);
            float span = right - left, R = span * 0.75f;
            for (int py = (int)((spring + 540f) * s); py < p.H; py++)
                for (int px = Mathf.Max(0, (int)((left - 60f + 960f) * s)); px <= Mathf.Min(p.W - 1, (int)((right + 60f + 960f) * s)); px++)
                {
                    float x = (px + 0.5f) / s - 960f, y = (py + 0.5f) / s - 540f;
                    float dl = Mathf.Sqrt((x - (left + R)) * (x - (left + R)) + (y - spring) * (y - spring));
                    float dr = Mathf.Sqrt((x - (right - R)) * (x - (right - R)) + (y - spring) * (y - spring));
                    bool inOpen = dl < R && dr < R && x > left && x < right;
                    bool inOuter = dl < R + thickness && dr < R + thickness && x > left - thickness * 0.6f && x < right + thickness * 0.6f;
                    if (!inOuter || inOpen) continue;
                    float grain = Paint.Fbm(x * 0.03f, y * 0.03f, 3, 78);
                    Color c = Color.Lerp(new Color(0.03f, 0.03f, 0.045f), new Color(0.1f, 0.1f, 0.13f), grain * 0.7f);
                    float rim = Mathf.Clamp01(1f - (Mathf.Min(dl, dr) - R) / 8f);
                    c = Color.Lerp(c, new Color(0.32f, 0.35f, 0.47f), rim * 0.5f);
                    // claveaux
                    float ang = Mathf.Atan2(y - spring, x - (left + right) / 2f);
                    if (Mathf.Abs(Mathf.Repeat(ang * 9f, 1f) - 0.5f) < 0.04f) c *= 0.5f;
                    c.a = 1f;
                    p.Px[py * p.W + px] = c;
                }
        }
    }
}
