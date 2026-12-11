using UnityEngine;

namespace CoeurDePierre.Presentation.Art
{
    /// <summary>
    /// Petite toile de peinture en mémoire : bruit, formes douces, traits, puis conversion en texture.
    /// Sert à fabriquer toute la matière graphique du jeu (pierre, métal, néons...) sans fichier image.
    /// </summary>
    public class Paint
    {
        public readonly int W, H;
        public readonly Color[] Px;

        public Paint(int w, int h, Color fill)
        {
            W = w; H = h;
            Px = new Color[w * h];
            for (int i = 0; i < Px.Length; i++) Px[i] = fill;
        }

        // ------------------------------------------------------------------ bruit

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 144269504);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
            }
        }

        /// <summary>Bruit lissé ; period > 0 le rend raccordable (pour les motifs répétés).</summary>
        public static float Noise(float x, float y, int seed, int period = 0)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int x1 = x0 + 1, y1 = y0 + 1;
            if (period > 0)
            {
                x0 = ((x0 % period) + period) % period; x1 = ((x1 % period) + period) % period;
                y0 = ((y0 % period) + period) % period; y1 = ((y1 % period) + period) % period;
            }
            float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed), c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        public static float Fbm(float x, float y, int octaves, int seed, int period = 0)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Noise(x, y, seed + i * 31, period) * amp;
                norm += amp;
                x *= 2f; y *= 2f; amp *= 0.5f;
                if (period > 0) period *= 2;
            }
            return sum / norm;
        }

        /// <summary>Bruit « crêtes » : fines veines claires, idéal pour fissures et marbrures.</summary>
        public static float Ridge(float x, float y, int octaves, int seed, int period = 0)
        {
            float n = Fbm(x, y, octaves, seed, period);
            return 1f - Mathf.Abs(n * 2f - 1f);
        }

        // ------------------------------------------------------------------ pinceaux

        public void Blend(int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || a <= 0f) return;
            int i = y * W + x;
            a = Mathf.Clamp01(a * c.a);
            Color d = Px[i];
            float outA = a + d.a * (1f - a);
            if (outA <= 0f) { Px[i] = new Color(0, 0, 0, 0); return; }
            Px[i] = new Color(
                (c.r * a + d.r * d.a * (1f - a)) / outA,
                (c.g * a + d.g * d.a * (1f - a)) / outA,
                (c.b * a + d.b * d.a * (1f - a)) / outA,
                outA);
        }

        /// <summary>Ajoute de la lumière (mode « addition »), pour les lueurs et néons.</summary>
        public void Add(int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || a <= 0f) return;
            int i = y * W + x;
            Color d = Px[i];
            Px[i] = new Color(Mathf.Min(1f, d.r + c.r * a), Mathf.Min(1f, d.g + c.g * a), Mathf.Min(1f, d.b + c.b * a), Mathf.Max(d.a, Mathf.Min(1f, a)));
        }

        public void Glow(float cx, float cy, float radius, Color c, float strength = 1f, bool additive = true)
        {
            int x0 = Mathf.Max(0, (int)(cx - radius)), x1 = Mathf.Min(W - 1, (int)(cx + radius));
            int y0 = Mathf.Max(0, (int)(cy - radius)), y1 = Mathf.Min(H - 1, (int)(cy + radius));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / radius;
                    if (d >= 1f) continue;
                    float a = (1f - d) * (1f - d) * strength;
                    if (additive) Add(x, y, c, a); else Blend(x, y, c, a);
                }
        }

        public void Disc(float cx, float cy, float r, Color c, float soft = 1f)
        {
            int x0 = Mathf.Max(0, (int)(cx - r - 2)), x1 = Mathf.Min(W - 1, (int)(cx + r + 2));
            int y0 = Mathf.Max(0, (int)(cy - r - 2)), y1 = Mathf.Min(H - 1, (int)(cy + r + 2));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    Blend(x, y, c, Mathf.Clamp01((r - d) / soft + 0.5f));
                }
        }

        public void RectFill(float x0, float y0, float x1, float y1, Color c)
        {
            for (int y = Mathf.Max(0, (int)y0); y < Mathf.Min(H, (int)Mathf.Ceil(y1)); y++)
                for (int x = Mathf.Max(0, (int)x0); x < Mathf.Min(W, (int)Mathf.Ceil(x1)); x++)
                    Blend(x, y, c, 1f);
        }

        /// <summary>Trait doux d'épaisseur donnée.</summary>
        public void Line(float ax, float ay, float bx, float by, float width, Color c, bool additive = false)
        {
            float pad = width + 2f;
            int x0 = Mathf.Max(0, (int)(Mathf.Min(ax, bx) - pad)), x1 = Mathf.Min(W - 1, (int)(Mathf.Max(ax, bx) + pad));
            int y0 = Mathf.Max(0, (int)(Mathf.Min(ay, by) - pad)), y1 = Mathf.Min(H - 1, (int)(Mathf.Max(ay, by) + pad));
            float dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float t = len2 > 0f ? Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / len2) : 0f;
                    float ex = ax + dx * t - px, ey = ay + dy * t - py;
                    float d = Mathf.Sqrt(ex * ex + ey * ey);
                    float a = Mathf.Clamp01(width * 0.5f - d + 0.5f);
                    if (additive) Add(x, y, c, a * c.a); else Blend(x, y, c, a);
                }
        }

        // ------------------------------------------------------------------ sortie

        public Texture2D ToTexture(bool repeat = false, FilterMode filter = FilterMode.Bilinear, bool keepReadable = false)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            tex.filterMode = filter;
            tex.SetPixels(Px);
            tex.Apply(false, !keepReadable);
            return tex;
        }

        public Sprite ToSprite(Vector4 border = default(Vector4), bool repeat = false, FilterMode filter = FilterMode.Bilinear)
        {
            var tex = ToTexture(repeat, filter);
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}
