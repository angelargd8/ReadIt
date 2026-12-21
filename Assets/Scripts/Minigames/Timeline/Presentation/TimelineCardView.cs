using UnityEngine;
using UnityEngine.UI;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class TimelineCardView : MonoBehaviour
    {
        [Header("Visual References")]

        [Tooltip("CanvasGroup attached a laraiz de la carta.")]
        [SerializeField]
        private CanvasGroup canvasGroup;

        [Tooltip("La carta esta seleccionada.")]
        [SerializeField]
        private GameObject selectionHighlight;

        [Tooltip("Imagen usada para mostrar en la sprite carta.")]
        [SerializeField]
        private Image cardImage;


        // Propiedades públicas de solo lectura.

        public bool IsSelected => selectionHighlight.activeSelf;

        public float Alpha => canvasGroup.alpha;

        public bool BlocksRaycasts => canvasGroup.blocksRaycasts;

        public bool IsInteractable => canvasGroup.interactable;


        // Comprueba que las referencias visuales estén configuradas.

        public bool HasValidReferences =>
            canvasGroup != null &&
            canvasGroup.gameObject == gameObject &&
            selectionHighlight != null &&
            selectionHighlight != gameObject &&
            selectionHighlight.transform.IsChildOf(transform) &&
            cardImage != null &&
            cardImage.gameObject != gameObject &&
            cardImage.transform.IsChildOf(transform) &&
            cardImage.gameObject != selectionHighlight;


        private void Awake()
        {
            if (!HasValidReferences)
            {
                Debug.LogError(
                    $"{nameof(TimelineCardView)}: " +
                    "Invalid or missing visual references.",
                    this
                );

                return;
            }

            ResetVisualState();
        }


        // Activa o desactiva el indicador de selección.

        public void SetSelected(bool selected)
        {
            selectionHighlight.SetActive(selected);
        }


        // Modifica la transparencia de la carta.

        public void SetAlpha(float alpha)
        {
            canvasGroup.alpha = Mathf.Clamp01(alpha);
        }


        // Controla la participación de la carta en los raycasts.

        public void SetBlocksRaycasts(bool blocksRaycasts)
        {
            canvasGroup.blocksRaycasts = blocksRaycasts;
        }


        // Configura el estado Interactable del CanvasGroup.

        public void SetInteractable(bool interactable)
        {
            canvasGroup.interactable = interactable;
        }


        // Restablece la configuración visual inicial.

        public void ResetVisualState()
        {
            SetSelected(false);
            SetAlpha(1f);
            SetBlocksRaycasts(true);
            SetInteractable(true);

            cardImage.gameObject.SetActive(true);
        }
    }
}