using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Timeline_Card))]
    public class TimelineCardClick :
        MonoBehaviour,
        IPointerClickHandler
    {
        [Header("Component References")]

        [SerializeField]
        private Timeline_Card card;

        private TimelineCardSelection selection;

        public bool HasValidReferences =>
            card != null &&
            card.gameObject == gameObject &&
            card.HasValidReferences;

        public bool IsBound => selection != null;

        private void Awake()
        {
            if (!HasValidReferences)
            {
                Debug.LogError(
                    "TimelineCardClick: Invalid card reference.",
                    this);
            }
        }

        // Conecta la carta con el sistema de selección.
        public bool Bind(TimelineCardSelection cardSelection)
        {
            if (!HasValidReferences ||
                cardSelection == null ||
                !cardSelection.HasValidReferences)
            {
                return false;
            }

            selection = cardSelection;

            return true;
        }

        // Detecta el clic mediante EventSystem.
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData == null ||
                eventData.button != PointerEventData.InputButton.Left ||
                eventData.dragging)
            {
                return;
            }

            if (!isActiveAndEnabled ||
                !HasValidReferences ||
                !IsBound ||
                !card.IsInitialized ||
                !card.View.IsInteractable ||
                !card.View.BlocksRaycasts)
            {
                return;
            }

            selection.TrySelectCard(card);
        }
    }
}