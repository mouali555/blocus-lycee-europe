using UnityEngine;
using UnityEngine.EventSystems;

namespace CoeurDePierre.Presentation
{
    /// <summary>Bouton vivant : grossit un peu au survol et rebondit au clic. Nécessite un Motion.</summary>
    [RequireComponent(typeof(Motion))]
    public class HoverPunch : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        public float hoverScale = 1.06f;
        Motion motion;

        void Awake() { motion = GetComponent<Motion>(); }

        public void OnPointerEnter(PointerEventData e) { motion.targetScale = hoverScale; AudioManager.Play("NavTick"); }
        public void OnPointerExit(PointerEventData e) { motion.targetScale = 1f; }
        public void OnPointerDown(PointerEventData e) { motion.Punch(-0.08f); }
    }
}
