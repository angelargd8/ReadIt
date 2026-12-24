using UnityEngine;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TimelineCardView))]
    public class Timeline_Card : MonoBehaviour, IHandCursorTarget
    {
        [Header("Component References")]

        [Tooltip("Visual component associated with this card.")]
        [SerializeField]
        private TimelineCardView cardView;


        // Identidad histórica asignada durante la ejecución.

        private TimelineCardData cardData;


        // Propiedades públicas de solo lectura.

        public TimelineCardData Data => cardData;

        public TimelineCardView View => cardView;

        public bool IsInitialized => cardData != null;
        public bool CanUseHandCursor => IsInitialized && cardView != null && cardView.IsInteractable && cardView.BlocksRaycasts;


        public string CardId =>
            IsInitialized ? cardData.CardId : null;

        public string Title =>
            IsInitialized ? cardData.Title : null;

        public string Description =>
            IsInitialized ? cardData.Description : null;

        public int HistoricalYear =>
            IsInitialized ? cardData.HistoricalYear : 0;

        public int ChronologicalOrder =>
            IsInitialized ? cardData.ChronologicalOrder : 0;


        // Comprueba la configuración del componente visual.

        public bool HasValidReferences =>
            cardView != null &&
            cardView.gameObject == gameObject &&
            cardView.HasValidReferences;


        // Asigna la identidad histórica una sola vez.

        public bool Initialize(TimelineCardData data)
        {
            if (IsInitialized)
            {
                Debug.LogWarning(
                    $"{nameof(Timeline_Card)}: " +
                    "The card is already initialized.",
                    this
                );

                return false;
            }

            if (!HasValidReferences)
            {
                Debug.LogError(
                    $"{nameof(Timeline_Card)}: " +
                    "Invalid or missing visual references.",
                    this
                );

                return false;
            }

            if (!IsValidCardData(data))
            {
                Debug.LogWarning(
                    $"{nameof(Timeline_Card)}: " +
                    "Invalid historical card data.",
                    this
                );

                return false;
            }

            cardData = data;

            return true;
        }


        // Validación básica de un acontecimiento individual.

        private static bool IsValidCardData(
            TimelineCardData data)
        {
            return data != null &&
                   !string.IsNullOrWhiteSpace(data.CardId) &&
                   !string.IsNullOrWhiteSpace(data.Title) &&
                   !string.IsNullOrWhiteSpace(data.Description) &&
                   data.HistoricalYear > 0 &&
                   data.ChronologicalOrder > 0;
        }
    }
}
