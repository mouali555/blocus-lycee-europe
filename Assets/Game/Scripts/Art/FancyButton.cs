using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation.Art
{
    /// <summary>
    /// Bouton du jeu : plaque biseautée à liseré d'or. Au survol il grossit, sa lueur monte et un reflet
    /// le traverse ; au clic il s'enfonce puis rebondit.
    /// </summary>
    public class FancyButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerClickHandler
    {
        public Action onClick;
        public Image plaque, glow;
        public Text label;
        public RectTransform shine;
        public float hoverScale = 1.05f;
        public float glowIdle = 0f, glowHover = 0.55f;
        public bool interactable = true;
        public bool pulse;               // lueur qui respire même sans survol (bouton principal)

        bool hover;
        float scale = 1f, punch, punchVel, shineT = -1f;
        Vector2 size;

        public static FancyButton Make(string name, Transform parent, Vector2 size, Vector2 pos, Color fill, string text,
                                       Kit.Face face, int fontSize, Color textColor, Color glowColor, Action onClick, bool engraved = false)
        {
            var rt = Ui.Rect(name, parent, size, pos);
            var b = rt.gameObject.AddComponent<FancyButton>();
            b.size = size;
            b.onClick = onClick;
            b.glow = Ui.Image("Lueur", rt, size * 1.5f + new Vector2(60f, 60f), Vector2.zero, Kit.WithAlpha(glowColor, 0f), Ui.SoftCircle);
            b.plaque = Kit.Sliced("Plaque", rt, size, Vector2.zero, Kit.Plaque(fill), Color.white, true);
            // le reflet est coupé aux bords de la plaque
            var clip = Ui.Rect("Découpe", rt, size - new Vector2(8f, 8f), Vector2.zero);
            clip.gameObject.AddComponent<RectMask2D>();
            var sh = Ui.Image("Reflet", clip, new Vector2(size.y * 0.9f, size.y * 2.2f), new Vector2(-size.x, 0f), new Color(1f, 1f, 1f, 0.22f), Ui.SoftCircle);
            sh.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -20f);
            b.shine = sh.rectTransform;
            b.label = Kit.Text("Texte", rt, size, new Vector2(0f, 1f), face, fontSize, textColor, TextAnchor.MiddleCenter, engraved);
            b.label.text = text;
            return b;
        }

        public void SetFill(Color fill) { plaque.sprite = Kit.Plaque(fill); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float target = interactable && hover ? hoverScale : 1f;
            scale = Mathf.Lerp(scale, target, 1f - Mathf.Exp(-14f * dt));
            // petit ressort amorti pour le rebond du clic
            punchVel += (-punch * 260f - punchVel * 16f) * dt;
            punch += punchVel * dt;
            transform.localScale = Vector3.one * (scale + punch);

            if (glow != null)
            {
                float a = interactable && hover ? glowHover : glowIdle;
                if (pulse && interactable) a = Mathf.Max(a, glowIdle + (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.6f)) * 0.25f);
                var c = glow.color; c.a = Mathf.MoveTowards(c.a, a, dt * 3f); glow.color = c;
            }

            if (shineT >= 0f)
            {
                shineT += dt / 0.5f;
                float k = shineT * shineT * (3f - 2f * shineT);
                shine.anchoredPosition = new Vector2(Mathf.Lerp(-size.x * 0.65f, size.x * 0.65f, k), 0f);
                if (shineT >= 1f) { shineT = -1f; shine.anchoredPosition = new Vector2(-size.x, 0f); }
            }
            else if (pulse && interactable && Mathf.Repeat(Time.unscaledTime, 3.5f) < dt) shineT = 0f;

            if (label != null && plaque != null) plaque.color = interactable ? Color.white : new Color(0.55f, 0.55f, 0.6f);
        }

        public void OnPointerEnter(PointerEventData e)
        {
            hover = true;
            if (!interactable) return;
            shineT = 0f;
            AudioManager.Play("NavTick");
        }

        public void OnPointerExit(PointerEventData e) { hover = false; }

        public void OnPointerDown(PointerEventData e)
        {
            if (interactable && e.button == PointerEventData.InputButton.Left) punchVel -= 2.2f;
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!interactable || e.button != PointerEventData.InputButton.Left) return;
            punchVel += 1.2f;
            if (onClick != null) onClick();
        }
    }

    /// <summary>Petites animations par coroutine, en temps réel (insensibles aux ralentis).</summary>
    public static class Tween
    {
        public static float EaseOut(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }
        public static float EaseInOut(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        public static IEnumerator Run(float duration, Action<float> step, float delay = 0f)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                step(t / duration);
                yield return null;
            }
            step(1f);
        }
    }
}
