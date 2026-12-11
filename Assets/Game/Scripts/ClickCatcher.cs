using UnityEngine;
using UnityEngine.EventSystems;

namespace CoeurDePierre.Presentation
{
    /// <summary>Attrape les clics sur le fond du plateau (clic droit = annuler, clic gauche = désélectionner).</summary>
    public class ClickCatcher : MonoBehaviour, IPointerClickHandler
    {
        public BattleController battle;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right) battle.OnRightClick();
            else battle.OnBackgroundClicked();
        }
    }
}
