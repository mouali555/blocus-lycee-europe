using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace CoeurDePierre.Presentation
{
    /// <summary>
    /// Boîte à effets visuels en interface : anneaux, éclairs, brume, pétales, dômes, rayons, glitchs...
    /// Chaque effet se lance d'un appel, se joue tout seul puis se détruit.
    /// Ces briques servent à composer la mise en scène de chaque carte (voir CardFx).
    /// </summary>
    public class Fx
    {
        readonly MonoBehaviour host;
        readonly RectTransform layer;
        readonly Motion shaker;
        static Sprite ring;

        public Fx(MonoBehaviour host, RectTransform layer, Motion shaker)
        {
            this.host = host;
            this.layer = layer;
            this.shaker = shaker;
        }

        // ------------------------------------------------------------------ briques de base

        Image Spawn(string name, Vector2 pos, Vector2 size, Color c, Sprite s)
        {
            return Ui.Image(name, layer, size, pos, c, s);
        }

        void Run(IEnumerator routine) { host.StartCoroutine(routine); }

        /// <summary>Appelle step(t) avec t de 0 à 1 pendant dur secondes, puis détruit les objets.</summary>
        IEnumerator Over(float dur, Action<float> step, params Component[] destroyAfter)
        {
            for (float a = 0f; a < dur; a += Time.deltaTime)
            {
                step(a / dur);
                yield return null;
            }
            step(1f);
            foreach (var c in destroyAfter) if (c != null) UnityEngine.Object.Destroy(c.gameObject);
        }

        static Color A(Color c, float a) { c.a = a; return c; }

        static Sprite Ring
        {
            get
            {
                if (ring != null) return ring;
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.1f);
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                    }
                tex.SetPixels32(px);
                tex.Apply();
                ring = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
                return ring;
            }
        }

        Image Line(Vector2 a, Vector2 b, float width, Color c)
        {
            var img = Spawn("Trait", (a + b) / 2f, new Vector2((b - a).magnitude, width), c, null);
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            return img;
        }

        // ------------------------------------------------------------------ effets

        public void Shake(float magnitude, float duration) { shaker.Shake(magnitude, duration); }

        /// <summary>Onde circulaire qui s'élargit en s'effaçant.</summary>
        public void Shockwave(Vector2 pos, Color c, float from, float to, float dur = 0.5f)
        {
            var img = Spawn("Onde", pos, Vector2.one * to, c, Ring);
            Run(Over(dur, t =>
            {
                float e = 1f - (1f - t) * (1f - t);
                img.rectTransform.localScale = Vector3.one * Mathf.Lerp(from / to, 1f, e);
                img.color = A(c, c.a * (1f - t));
            }, img));
        }

        /// <summary>Halo lumineux qui gonfle puis s'éteint.</summary>
        public void Glow(Vector2 pos, Color c, float size, float dur = 0.5f)
        {
            var img = Spawn("Halo", pos, Vector2.one * size, c, Ui.SoftCircle);
            Run(Over(dur, t =>
            {
                img.rectTransform.localScale = Vector3.one * (0.6f + 0.5f * Mathf.Sin(t * Mathf.PI * 0.5f));
                img.color = A(c, c.a * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.3f)));
            }, img));
        }

        /// <summary>Flash plein écran.</summary>
        public void Flash(Color c, float dur = 0.35f)
        {
            var img = Spawn("Flash", Vector2.zero, new Vector2(2200f, 1300f), c, null);
            Run(Over(dur, t => img.color = A(c, c.a * (1f - t) * (1f - t)), img));
        }

        /// <summary>Éclair en zigzag, avec une branche, qui scintille.</summary>
        public void Lightning(Vector2 from, Vector2 to, Color c, float dur = 0.35f, float width = 6f)
        {
            Run(LightningRoutine(from, to, c, dur, width));
        }

        IEnumerator LightningRoutine(Vector2 from, Vector2 to, Color c, float dur, float width)
        {
            var parts = new System.Collections.Generic.List<Image>();
            float elapsed = 0f;
            while (elapsed < dur)
            {
                foreach (var p in parts) UnityEngine.Object.Destroy(p.gameObject);
                parts.Clear();
                float fade = 1f - elapsed / dur;
                BuildBolt(parts, from, to, 9, 38f, width, A(c, fade));
                Vector2 mid = Vector2.Lerp(from, to, Random.Range(0.3f, 0.6f));
                BuildBolt(parts, mid, mid + (Vector2)(Quaternion.Euler(0, 0, Random.Range(-50f, 50f)) * (to - from) * 0.35f), 4, 22f, width * 0.6f, A(c, fade * 0.8f));
                var glow = Spawn("Lueur d'éclair", to, Vector2.one * 160f, A(c, 0.6f * fade), Ui.SoftCircle);
                parts.Add(glow);
                yield return new WaitForSeconds(0.05f);
                elapsed += 0.05f;
            }
            foreach (var p in parts) UnityEngine.Object.Destroy(p.gameObject);
        }

        void BuildBolt(System.Collections.Generic.List<Image> parts, Vector2 a, Vector2 b, int segments, float jitter, float width, Color c)
        {
            Vector2 prev = a;
            Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized;
            for (int i = 1; i <= segments; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)segments);
                if (i < segments) p += normal * Random.Range(-jitter, jitter);
                parts.Add(Line(prev, p, width * 2.6f, A(c, c.a * 0.35f)));
                parts.Add(Line(prev, p, width, A(Color.Lerp(c, Color.white, 0.6f), c.a)));
                prev = p;
            }
        }

        /// <summary>Orbe qui file d'un point à un autre en laissant une traînée.</summary>
        public void Bolt(Vector2 from, Vector2 to, Color c, float dur = 0.35f, float size = 60f)
        {
            var orb = Spawn("Orbe", from, Vector2.one * size, c, Ui.SoftCircle);
            var core = Spawn("Cœur d'orbe", from, Vector2.one * size * 0.4f, Color.white, Ui.SoftCircle);
            Vector2 bend = new Vector2(-(to - from).y, (to - from).x).normalized * Random.Range(-80f, 80f);
            Run(Over(dur, t =>
            {
                Vector2 p = Vector2.Lerp(from, to, t) + bend * Mathf.Sin(t * Mathf.PI);
                orb.rectTransform.anchoredPosition = p;
                core.rectTransform.anchoredPosition = p;
                if (Random.value < 0.7f) Particles(p, c, 1, 40f, 0.35f, 0f, 14f);
            }, orb, core));
        }

        /// <summary>Gerbe de particules (vitesse, gravité, taille).</summary>
        public void Particles(Vector2 pos, Color c, int count, float speed, float life = 0.6f, float gravity = -500f, float size = 18f)
        {
            Run(ParticlesRoutine(pos, c, count, speed, life, gravity, size, Vector2.zero, 0f));
        }

        /// <summary>Particules qui montent doucement (soins, bonus, braises).</summary>
        public void Rising(Vector2 pos, Color c, int count, float spread = 90f, float life = 1.1f)
        {
            Run(ParticlesRoutine(pos, c, count, 40f, life, 260f, 16f, new Vector2(spread, 30f), 1.5f));
        }

        IEnumerator ParticlesRoutine(Vector2 pos, Color c, int count, float speed, float life, float gravity, float size, Vector2 area, float sway)
        {
            var parts = new Image[count];
            var vel = new Vector2[count];
            var phase = new float[count];
            for (int i = 0; i < count; i++)
            {
                float s = size * Random.Range(0.6f, 1.4f);
                Vector2 start = pos + new Vector2(Random.Range(-area.x, area.x), Random.Range(-area.y, area.y));
                parts[i] = Spawn("Particule", start, Vector2.one * s, c, Ui.SoftCircle);
                vel[i] = Random.insideUnitCircle.normalized * speed * Random.Range(0.3f, 1f);
                phase[i] = Random.value * 6f;
            }
            for (float a = 0f; a < life; a += Time.deltaTime)
            {
                for (int i = 0; i < count; i++)
                {
                    vel[i] *= 1f - 2.5f * Time.deltaTime;
                    vel[i].y += gravity * Time.deltaTime;
                    var rt = parts[i].rectTransform;
                    rt.anchoredPosition += (vel[i] + new Vector2(Mathf.Sin(a * 6f + phase[i]) * 60f * sway, 0f)) * Time.deltaTime;
                    parts[i].color = A(c, c.a * (1f - a / life));
                }
                yield return null;
            }
            foreach (var p in parts) UnityEngine.Object.Destroy(p.gameObject);
        }

        /// <summary>Nappe de brume qui s'étale et se dissipe.</summary>
        public void Fog(Vector2 pos, Color c, int puffs, float radius, float dur = 1.1f)
        {
            for (int i = 0; i < puffs; i++)
            {
                Vector2 p = pos + Random.insideUnitCircle * radius * 0.5f;
                Vector2 drift = Random.insideUnitCircle * radius * 0.6f;
                float size = radius * Random.Range(0.9f, 1.5f);
                var img = Spawn("Brume", p, Vector2.one * size, A(c, 0f), Ui.SoftCircle);
                float delay = i * 0.04f;
                Run(Over(dur + delay, t =>
                {
                    float k = Mathf.Clamp01((t * (dur + delay) - delay) / dur);
                    img.rectTransform.anchoredPosition = p + drift * k;
                    img.rectTransform.localScale = Vector3.one * (0.6f + 0.6f * k);
                    img.color = A(c, c.a * Mathf.Sin(Mathf.PI * k));
                }, img));
            }
        }

        /// <summary>Pétales qui tombent en se balançant.</summary>
        public void Petals(Vector2 pos, Color c, int count, float width = 260f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 start = pos + new Vector2(Random.Range(-width, width) * 0.5f, Random.Range(160f, 320f));
                var img = Spawn("Pétale", start, new Vector2(18f, 11f), c, Ui.SoftCircle);
                float phase = Random.value * 6f, fall = Random.Range(160f, 260f), life = Random.Range(1.2f, 1.7f);
                Run(Over(life, t =>
                {
                    float s = t * life;
                    img.rectTransform.anchoredPosition = start + new Vector2(Mathf.Sin(s * 3f + phase) * 40f, -fall * s);
                    img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(s * 4f + phase) * 70f);
                    img.color = A(c, c.a * Mathf.Clamp01((1f - t) * 3f));
                }, img));
            }
        }

        /// <summary>Cercle magique qui apparaît, tourne avec ses runes, puis s'éteint.</summary>
        public void MagicCircle(Vector2 pos, Color c, float size, float dur = 1f)
        {
            var root = Ui.Rect("Cercle magique", layer, Vector2.one * size, pos);
            var outer = Ui.Image("Anneau", root, Vector2.one * size, Vector2.zero, c, Ring);
            var inner = Ui.Image("Anneau intérieur", root, Vector2.one * size * 0.68f, Vector2.zero, c, Ring);
            for (int i = 0; i < 8; i++)
            {
                float ang = i * 45f * Mathf.Deg2Rad;
                var rune = Ui.Image("Rune", root, new Vector2(size * 0.09f, size * 0.03f),
                                    new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * size * 0.39f, c);
                rune.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 45f + 90f);
            }
            var glow = Ui.Image("Lueur", root, Vector2.one * size * 0.9f, Vector2.zero, A(c, 0.35f), Ui.SoftCircle);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            Run(Over(dur, t =>
            {
                root.localScale = Vector3.one * (t < 0.2f ? Mathf.Lerp(0.3f, 1.05f, t / 0.2f) : Mathf.Lerp(1.05f, 1f, (t - 0.2f) * 2f));
                root.localRotation = Quaternion.Euler(0f, 0f, t * 140f);
                inner.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -t * 320f);
                group.alpha = t < 0.7f ? 1f : (1f - t) / 0.3f;
                glow.color = A(c, 0.35f * (0.7f + 0.3f * Mathf.Sin(t * 30f)));
            }, root));
        }

        /// <summary>Dôme protecteur ; shatter = il vole en éclats.</summary>
        public void Dome(Vector2 pos, Color c, float size, bool shatter, float dur = 0.9f)
        {
            var fill = Spawn("Dôme", pos, Vector2.one * size, A(c, 0f), Ui.SoftCircle);
            var edge = Spawn("Bord du dôme", pos, Vector2.one * size, A(c, 0f), Ring);
            Run(Over(dur, t =>
            {
                float grow = Mathf.Clamp01(t / 0.25f);
                float scale = Mathf.Lerp(0.4f, 1f, 1f - (1f - grow) * (1f - grow));
                fill.rectTransform.localScale = edge.rectTransform.localScale = Vector3.one * scale;
                float alpha = shatter ? (t < 0.55f ? 1f : 0f) : (t < 0.7f ? 1f : (1f - t) / 0.3f);
                fill.color = A(c, 0.28f * alpha);
                edge.color = A(c, 0.95f * alpha * (0.8f + 0.2f * Mathf.Sin(t * 40f)));
            }, fill, edge));
            if (shatter) host.StartCoroutine(Delay(dur * 0.55f, () => Shards(pos, c, 16, size * 0.45f)));
        }

        /// <summary>Éclats anguleux projetés autour d'un point.</summary>
        public void Shards(Vector2 pos, Color c, int count, float radius = 80f)
        {
            for (int i = 0; i < count; i++)
            {
                float ang = Random.value * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 start = pos + dir * radius;
                var img = Spawn("Éclat", start, new Vector2(Random.Range(14f, 30f), Random.Range(5f, 10f)), c, null);
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
                float speed = Random.Range(250f, 520f), spin = Random.Range(-720f, 720f);
                Run(Over(0.6f, t =>
                {
                    img.rectTransform.anchoredPosition = start + dir * speed * t * 0.6f + new Vector2(0f, -300f * t * t);
                    img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + spin * t);
                    img.color = A(c, 1f - t);
                }, img));
            }
        }

        /// <summary>Rayon lumineux entre deux points.</summary>
        public void Beam(Vector2 from, Vector2 to, Color c, float dur = 0.6f, float width = 26f)
        {
            var outer = Line(from, to, width, A(c, 0f));
            var core = Line(from, to, width * 0.3f, A(Color.white, 0f));
            Run(Over(dur, t =>
            {
                float a = Mathf.Sin(Mathf.PI * t);
                outer.color = A(c, 0.7f * a);
                core.color = A(Color.white, 0.9f * a);
                outer.rectTransform.sizeDelta = new Vector2(outer.rectTransform.sizeDelta.x, width * (0.7f + 0.3f * Mathf.Sin(t * 40f)));
            }, outer, core));
        }

        /// <summary>Traits de vitesse (course, fuite, charge).</summary>
        public void Streaks(Vector2 from, Vector2 to, Color c, int count = 10, float dur = 0.35f)
        {
            Vector2 dir = (to - from).normalized, normal = new Vector2(-dir.y, dir.x);
            for (int i = 0; i < count; i++)
            {
                Vector2 off = normal * Random.Range(-70f, 70f);
                float len = Random.Range(80f, 200f), delay = Random.Range(0f, dur * 0.4f);
                var img = Line(from + off, from + off + dir * len, Random.Range(3f, 7f), A(c, 0f));
                Run(Over(dur + delay, t =>
                {
                    float k = Mathf.Clamp01((t * (dur + delay) - delay) / dur);
                    Vector2 head = Vector2.Lerp(from, to, k) + off;
                    img.rectTransform.anchoredPosition = head - dir * len * 0.5f;
                    img.color = A(c, c.a * Mathf.Sin(Mathf.PI * k));
                }, img));
            }
        }

        /// <summary>Distorsion numérique : bandes colorées qui sautent (univers cyberpunk).</summary>
        public void Glitch(Vector2 pos, Vector2 area, float dur = 0.45f)
        {
            Run(GlitchRoutine(pos, area, dur));
        }

        IEnumerator GlitchRoutine(Vector2 pos, Vector2 area, float dur)
        {
            var colors = new[] { new Color(0.2f, 0.95f, 1f, 0.8f), new Color(1f, 0.2f, 0.7f, 0.8f), new Color(1f, 1f, 1f, 0.7f) };
            var bars = new System.Collections.Generic.List<Image>();
            for (float a = 0f; a < dur; a += 0.04f)
            {
                foreach (var b in bars) UnityEngine.Object.Destroy(b.gameObject);
                bars.Clear();
                int n = Random.Range(3, 7);
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = pos + new Vector2(Random.Range(-area.x, area.x) * 0.3f, Random.Range(-area.y, area.y) * 0.5f);
                    bars.Add(Spawn("Glitch", p, new Vector2(area.x * Random.Range(0.4f, 1.2f), Random.Range(4f, 18f)), colors[Random.Range(0, colors.Length)], null));
                }
                yield return new WaitForSeconds(0.04f);
            }
            foreach (var b in bars) UnityEngine.Object.Destroy(b.gameObject);
        }

        /// <summary>Toile d'araignée qui se tisse autour d'un point.</summary>
        public void Web(Vector2 pos, Color c, float radius = 150f, float dur = 1f)
        {
            var root = Ui.Rect("Toile", layer, Vector2.one * radius * 2f, pos);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            const int spokes = 10;
            for (int i = 0; i < spokes; i++)
            {
                float ang = i * Mathf.PI * 2f / spokes;
                var line = Ui.Image("Fil", root, new Vector2(radius, 2f), new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius * 0.5f, c);
                line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
            }
            for (int r = 1; r <= 3; r++)
                Ui.Image("Spirale", root, Vector2.one * radius * 2f * r / 3.2f, Vector2.zero, A(c, 0.8f), Ring);
            Run(Over(dur, t =>
            {
                root.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(t / 0.3f));
                root.localRotation = Quaternion.Euler(0f, 0f, t * 25f);
                group.alpha = t < 0.7f ? 1f : (1f - t) / 0.3f;
            }, root));
        }

        public IEnumerator Delay(float seconds, Action then)
        {
            yield return new WaitForSeconds(seconds);
            then();
        }
    }
}
