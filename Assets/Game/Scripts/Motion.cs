using UnityEngine;

namespace CoeurDePierre.Presentation
{
    /// <summary>
    /// Fait glisser un élément d'interface vers une cible (position, taille, rotation) avec un amorti
    /// naturel, l'incline selon sa vitesse, et sait rebondir (Punch) ou trembler (Shake).
    /// Le code de jeu ne fait que changer les cibles : l'animation se fait toute seule.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class Motion : MonoBehaviour
    {
        public Vector2 targetPos;
        public float targetScale = 1f;
        public float targetRot;

        [Header("Réactivité (plus haut = plus rapide)")]
        public float posSharpness = 14f;
        public float scaleSharpness = 16f;
        public float rotSharpness = 14f;

        [Header("Inclinaison quand la carte bouge")]
        public float tiltFromVelocity = 0.025f;
        public float maxTilt = 16f;

        RectTransform rt;
        Vector2 pos, lastPos, shakeOffset;
        float scale = 1f, rot;
        float punch, punchVel;
        float shakeTime, shakeDur, shakeMag;

        public Vector2 CurrentPos { get { return pos; } }

        void Awake()
        {
            rt = (RectTransform)transform;
            pos = lastPos = targetPos = rt.anchoredPosition;
        }

        public void Teleport(Vector2 p, float s = 1f, float r = 0f)
        {
            pos = lastPos = targetPos = p;
            scale = targetScale = s;
            rot = targetRot = r;
            Apply();
        }

        /// <summary>Petit rebond de taille, par exemple 0.15 pour +15 %.</summary>
        public void Punch(float amount) { punchVel += amount * 17f; }

        public void Shake(float magnitude, float duration)
        {
            shakeMag = magnitude;
            shakeDur = shakeTime = Mathf.Max(0.01f, duration);
        }

        void Update()
        {
            float dt = Time.deltaTime; // se fige pendant les pauses d'impact (timeScale proche de 0)
            if (dt <= 0f) return;

            pos = Vector2.Lerp(pos, targetPos, 1f - Mathf.Exp(-posSharpness * dt));
            scale = Mathf.Lerp(scale, targetScale, 1f - Mathf.Exp(-scaleSharpness * dt));

            Vector2 vel = (pos - lastPos) / dt;
            lastPos = pos;
            float tilt = Mathf.Clamp(-vel.x * tiltFromVelocity, -maxTilt, maxTilt);
            rot = Mathf.LerpAngle(rot, targetRot + tilt, 1f - Mathf.Exp(-rotSharpness * dt));

            // ressort amorti pour le rebond
            punchVel += (-300f * punch - 18f * punchVel) * dt;
            punch += punchVel * dt;

            if (shakeTime > 0f)
            {
                shakeTime -= dt;
                shakeOffset = Random.insideUnitCircle * shakeMag * Mathf.Clamp01(shakeTime / shakeDur);
            }
            else shakeOffset = Vector2.zero;

            Apply();
        }

        void Apply()
        {
            rt.anchoredPosition = pos + shakeOffset;
            rt.localScale = Vector3.one * Mathf.Max(0.01f, scale + punch);
            rt.localRotation = Quaternion.Euler(0f, 0f, rot);
        }
    }
}
