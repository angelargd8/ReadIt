using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Timeline_Card))]
    [RequireComponent(typeof(TimelineCardLayout))]
    public class TimelineCardDrag :
        MonoBehaviour,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler
    {
        [Header("Component References")]

        [SerializeField]
        private Timeline_Card card;

        private TimelineDragController dragController;

        public bool HasValidReferences =>
            card != null &&
            card.gameObject == gameObject &&
            card.HasValidReferences;

        public bool IsBound => dragController != null;

        public bool IsDragging =>
            IsBound &&
            dragController.IsDragging &&
            dragController.DraggedCard == card;

        private void Awake()
        {
            if (!HasValidReferences)
            {
                Debug.LogError(
                    "TimelineCardDrag: Invalid card reference.",
                    this);
            }
        }

        // Conecta la carta con el controlador de arrastre.
        public bool Bind(TimelineDragController controller)
        {
            if (!HasValidReferences ||
                controller == null ||
                !controller.HasValidReferences)
            {
                return false;
            }

            dragController = controller;

            return true;
        }

        // Inicia el movimiento.
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!isActiveAndEnabled ||
                !HasValidReferences ||
                !IsBound ||
                eventData == null ||
                eventData.button !=
                    PointerEventData.InputButton.Left)
            {
                return;
            }

            // Impedir que un arrastre termine como un clic.
            eventData.eligibleForClick = false;

            dragController.TryBeginDrag(card, eventData);
        }

        // Actualiza el movimiento.
        public void OnDrag(PointerEventData eventData)
        {
            if (!IsDragging)
            {
                return;
            }

            dragController.UpdateDrag(card, eventData);
        }

        // Finaliza el movimiento.
        public void OnEndDrag(PointerEventData eventData)
        {
            if (!IsDragging)
            {
                return;
            }

            dragController.EndDrag(card, eventData);
        }

        private void OnDisable()
        {
            if (IsDragging)
            {
                dragController.CancelDrag(card);
            }
        }
    }
}