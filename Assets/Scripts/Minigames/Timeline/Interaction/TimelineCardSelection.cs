using UnityEngine;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    public class TimelineCardSelection : MonoBehaviour
    {
        [Header("Component References")]

        [SerializeField]
        private TimelinePreviewUI previewUI;

        public Timeline_Card SelectedCard { get; private set; }

        public bool HasSelection => SelectedCard != null;

        public bool HasValidReferences =>
            previewUI != null &&
            previewUI.HasValidReferences;

        private void Awake()
        {
            if (!HasValidReferences)
            {
                Debug.LogError(
                    "TimelineCardSelection: Invalid preview reference.",
                    this);
            }
        }

        private void OnEnable()
        {
            if (previewUI != null)
            {
                previewUI.CloseRequested += ClearSelection;
            }
        }

        private void OnDisable()
        {
            if (previewUI != null)
            {
                previewUI.CloseRequested -= ClearSelection;
            }

            ClearSelection();
        }

        // Selecciona una carta y muestra su contenido.
        public bool TrySelectCard(Timeline_Card card)
        {
            if (!isActiveAndEnabled ||
                !HasValidReferences ||
                !previewUI.isActiveAndEnabled)
            {
                return false;
            }

            if (card == null ||
                !card.isActiveAndEnabled ||
                !card.IsInitialized ||
                !card.HasValidReferences ||
                !card.View.IsInteractable)
            {
                return false;
            }

            // Mostrar el contenido antes de cambiar la selección.
            if (!previewUI.ShowCard(card.Data))
            {
                return false;
            }

            // Eliminar el resaltado de la carta anterior.
            if (SelectedCard != null &&
                SelectedCard != card)
            {
                SelectedCard.View.SetSelected(false);
            }

            SelectedCard = card;

            SelectedCard.View.SetSelected(true);

            return true;
        }

        // Elimina la selección y restablece el panel.
        public void ClearSelection()
        {
            if (SelectedCard != null &&
                SelectedCard.View != null)
            {
                SelectedCard.View.SetSelected(false);
            }

            SelectedCard = null;

            if (previewUI != null)
            {
                previewUI.ShowEmptyState();
            }
        }
    }
}