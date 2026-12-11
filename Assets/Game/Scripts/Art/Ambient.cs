using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation.Art
{
    /// <summary>Dégradé vertical sur un texte (titres gravés).</summary>
    public class GradientText : BaseMeshEffect
    {
        public Color top = Color.white, bottom = Color.gray;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var v = new UIVertex();
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                min = Mathf.Min(min, v.position.y);
                max = Mathf.Max(max, v.position.y);
            }
            float h = Mathf.Max(1f, max - min);
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                Color g = Color.Lerp(bottom, top, (v.position.y - min) / h);
                Color c = v.color;
                v.color = new Color(g.r, g.g, g.b, c.a);
                vh.SetUIVertex(v, i);
            }
        }
    }

    /// <summary>
    /// Garde toute la zone de référence 1920 × 1080 visible quel que soit le format de la fenêtre :
    /// sur un écran plus large on s'aligne sur la hauteur, sur un écran plus haut sur la largeur.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public class FitReference : MonoBehaviour
    {
        CanvasScaler scaler;
        void Awake() { scaler = GetComponent<CanvasScaler>(); Apply(); }
        void Update() { Apply(); }
        void Apply()
        {
            float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f;
            scaler.matchWidthOrHeight = aspect >= 16f / 9f ? 1f : 0f;
        }
    }

    /// <summary>Champ de particules d'ambiance (poussière, braises, pixels, données...). Léger : de simples images.</summary>
    public class Drift : MonoBehaviour
    {
        public Sprite sprite;
        public int count = 40;
        public Vector2 area = new Vector2(1920f, 1080f);
        public Vector2 velocity = new Vector2(0f, 20f);
        public Vector2 sizeRange = new Vector2(3f, 9f);
        public Color colorA = Color.white, colorB = Color.white;
        public float maxAlpha = 0.6f;
        public float wobble = 12f;
        public float twinkle = 1.2f;
        public bool snapToPixels;

        struct Mote { public RectTransform rt; public Image img; public Vector2 pos; public float phase, speed, alpha; }
        readonly List<Mote> motes = new List<Mote>();

        public static Drift Create(Transform parent, string name, Sprite sprite, int count, Vector2 area, Vector2 velocity,
                                   Vector2 sizeRange, Color a, Color b, float maxAlpha)
        {
            var rt = Ui.Rect(name, parent, area, Vector2.zero);
            var d = rt.gameObject.AddComponent<Drift>();
            d.sprite = sprite; d.count = count; d.area = area; d.velocity = velocity;
            d.sizeRange = sizeRange; d.colorA = a; d.colorB = b; d.maxAlpha = maxAlpha;
            return d;
        }

        void Start()
        {
            for (int i = 0; i < count; i++)
            {
                float s = Random.Range(sizeRange.x, sizeRange.y);
                var img = Ui.Image("Particule", transform, new Vector2(s, s), Vector2.zero, Color.Lerp(colorA, colorB, Random.value), sprite);
                var m = new Mote
                {
                    rt = img.rectTransform, img = img,
                    pos = new Vector2(Random.Range(-area.x, area.x) * 0.5f, Random.Range(-area.y, area.y) * 0.5f),
                    phase = Random.value * 100f, speed = Random.Range(0.6f, 1.4f), alpha = Random.Range(0.35f, 1f)
                };
                motes.Add(m);
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            for (int i = 0; i < motes.Count; i++)
            {
                var m = motes[i];
                m.pos += velocity * m.speed * dt;
                // retour de l'autre côté quand la particule sort de la zone
                if (m.pos.y > area.y * 0.5f) m.pos.y -= area.y;
                if (m.pos.y < -area.y * 0.5f) m.pos.y += area.y;
                if (m.pos.x > area.x * 0.5f) m.pos.x -= area.x;
                if (m.pos.x < -area.x * 0.5f) m.pos.x += area.x;
                Vector2 p = m.pos + new Vector2(Mathf.Sin(t * 0.7f + m.phase) * wobble, Mathf.Cos(t * 0.5f + m.phase) * wobble * 0.4f);
                if (snapToPixels) p = new Vector2(Mathf.Round(p.x / 4f) * 4f, Mathf.Round(p.y / 4f) * 4f);
                m.rt.anchoredPosition = p;
                // apparition / disparition douce près des bords haut et bas
                float edge = Mathf.Clamp01((area.y * 0.5f - Mathf.Abs(m.pos.y)) / (area.y * 0.15f));
                float tw = twinkle > 0f ? 0.55f + 0.45f * Mathf.Sin(t * twinkle * m.speed * 3f + m.phase) : 1f;
                var c = m.img.color; c.a = maxAlpha * m.alpha * edge * tw; m.img.color = c;
                motes[i] = m;
            }
        }
    }

    /// <summary>Balancement doux de la rotation, de la position, de l'opacité et de l'échelle.</summary>
    public class Sway : MonoBehaviour
    {
        public float angle, angleSpeed = 0.3f;
        public Vector2 offset; public float offsetSpeed = 0.25f;
        public float alphaMin = 1f, alphaMax = 1f, alphaSpeed = 1f;
        public float scaleAmp, scaleSpeed = 1f;
        public float phase;
        Graphic g; RectTransform rt; Vector2 home; float baseRot; Color baseColor;

        public static Sway On(Component c) { var s = c.gameObject.GetComponent<Sway>(); return s != null ? s : c.gameObject.AddComponent<Sway>(); }

        void Start()
        {
            rt = (RectTransform)transform;
            g = GetComponent<Graphic>();
            home = rt.anchoredPosition;
            baseRot = rt.localEulerAngles.z;
            if (g != null) baseColor = g.color;
            if (phase == 0f) phase = Random.value * 10f;
        }

        void Update()
        {
            float t = Time.unscaledTime + phase;
            if (angle != 0f) rt.localRotation = Quaternion.Euler(0f, 0f, baseRot + Mathf.Sin(t * angleSpeed) * angle);
            if (offset != Vector2.zero) rt.anchoredPosition = home + new Vector2(Mathf.Sin(t * offsetSpeed) * offset.x, Mathf.Sin(t * offsetSpeed * 1.3f + 1f) * offset.y);
            if (g != null && (alphaMin != 1f || alphaMax != 1f))
            {
                var c = baseColor; c.a = baseColor.a * Mathf.Lerp(alphaMin, alphaMax, 0.5f + 0.5f * Mathf.Sin(t * alphaSpeed)); g.color = c;
            }
            if (scaleAmp != 0f) rt.localScale = Vector3.one * (1f + Mathf.Sin(t * scaleSpeed) * scaleAmp);
        }
    }

    /// <summary>Vacillement irrégulier (flamme de bougie, néon fatigué).</summary>
    public class Flicker : MonoBehaviour
    {
        public float min = 0.6f, max = 1f, speed = 6f;
        public bool neonDropouts;
        Graphic g; Color baseColor; float seed; float dropout;

        void Start() { g = GetComponent<Graphic>(); baseColor = g.color; seed = Random.value * 100f; }

        void Update()
        {
            float t = Time.unscaledTime * speed + seed;
            float n = Mathf.PerlinNoise(t, seed) * 0.7f + Mathf.PerlinNoise(t * 2.7f, seed + 5f) * 0.3f;
            float k = Mathf.Lerp(min, max, n);
            if (neonDropouts)
            {
                if (dropout > 0f) { dropout -= Time.unscaledDeltaTime; k *= 0.25f; }
                else if (Random.value < Time.unscaledDeltaTime * 0.15f) dropout = Random.Range(0.04f, 0.18f);
            }
            var c = baseColor; c.a = baseColor.a * k; g.color = c;
        }
    }

    /// <summary>Fait défiler la texture d'une RawImage (brume, pluie de données, lignes de balayage).</summary>
    public class UvScroll : MonoBehaviour
    {
        public Vector2 speed = new Vector2(0.01f, 0f);
        RawImage img;
        void Start() { img = GetComponent<RawImage>(); }
        void Update()
        {
            var r = img.uvRect;
            r.x = Mathf.Repeat(r.x + speed.x * Time.unscaledDeltaTime, 1f);
            r.y = Mathf.Repeat(r.y + speed.y * Time.unscaledDeltaTime, 1f);
            img.uvRect = r;
        }
    }

    /// <summary>Guirlande d'ampoules : une vague de lumière court le long de la liste.</summary>
    public class Chase : MonoBehaviour
    {
        public readonly List<Graphic> bulbs = new List<Graphic>();
        public Color on = Color.white, off = new Color(1f, 1f, 1f, 0.25f);
        public float speed = 8f;
        public int every = 3;

        void Update()
        {
            int step = Mathf.FloorToInt(Time.unscaledTime * speed);
            for (int i = 0; i < bulbs.Count; i++)
                bulbs[i].color = ((i + step) % every == 0) ? on : off;
        }
    }

    /// <summary>Balayage : un objet traverse une zone en boucle (ligne de scan, reflet sur un bouton).</summary>
    public class Sweep : MonoBehaviour
    {
        public Vector2 from, to;
        public float duration = 3f, pause = 2f;
        public float phase;
        RectTransform rt; Graphic g; float baseA = 1f;
        void Start() { rt = (RectTransform)transform; g = GetComponent<Graphic>(); if (g != null) baseA = g.color.a; }
        void Update()
        {
            float cycle = duration + pause;
            float t = Mathf.Repeat(Time.unscaledTime + phase, cycle);
            float k = Mathf.Clamp01(t / duration);
            rt.anchoredPosition = Vector2.Lerp(from, to, k * k * (3f - 2f * k));
            if (g != null) { var c = g.color; c.a = t < duration ? baseA * Mathf.Sin(k * Mathf.PI) : 0f; g.color = c; }
        }
    }

    /// <summary>Petits blocs de distorsion qui apparaissent au hasard (station de Johann).</summary>
    public class GlitchBlocks : MonoBehaviour
    {
        public Vector2 area = new Vector2(1920f, 1080f);
        public Color[] colors = { new Color(0.2f, 0.9f, 1f, 0.35f), new Color(1f, 0.2f, 0.6f, 0.3f) };
        public float rate = 1.5f;
        readonly List<Image> pool = new List<Image>();
        readonly List<float> life = new List<float>();

        void Start()
        {
            for (int i = 0; i < 10; i++)
            {
                var img = Ui.Image("Bloc", transform, new Vector2(100f, 10f), Vector2.zero, Color.clear);
                pool.Add(img); life.Add(0f);
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < pool.Count; i++)
            {
                if (life[i] > 0f)
                {
                    life[i] -= dt;
                    if (life[i] <= 0f) pool[i].color = Color.clear;
                    else if (Random.value < 0.3f) pool[i].rectTransform.anchoredPosition += new Vector2(Random.Range(-12f, 12f), 0f);
                }
            }
            if (Random.value < rate * dt)
            {
                // une salve de 2 à 4 blocs alignés, comme un signal qui décroche
                float y = Random.Range(-area.y, area.y) * 0.5f, x = Random.Range(-area.x, area.x) * 0.5f;
                int burst = Random.Range(2, 5);
                for (int i = 0, k = 0; i < pool.Count && k < burst; i++)
                {
                    if (life[i] > 0f) continue;
                    pool[i].rectTransform.sizeDelta = new Vector2(Random.Range(40f, 260f), Random.Range(3f, 14f));
                    pool[i].rectTransform.anchoredPosition = new Vector2(x + Random.Range(-60f, 60f), y + k * 16f);
                    pool[i].color = colors[Random.Range(0, colors.Length)];
                    life[i] = Random.Range(0.05f, 0.22f);
                    k++;
                }
            }
        }
    }
}
