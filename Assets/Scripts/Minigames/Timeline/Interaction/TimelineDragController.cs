using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    public class TimelineDragController : MonoBehaviour
    {
        [Header("Component References")]

        [SerializeField]
        private TimelineDrawer drawer;

        [SerializeField]
        private TimelineCardSelection cardSelection;

        [SerializeField]
        private RectTransform dragLayer;

        [Header("Timeline Slots")]

        [SerializeField]
        private TimelineSlot[] slots;

        [Header("Drag Settings")]

        [SerializeField]
        [Range(0f, 1f)]
        private float dragAlpha = 0.8f;

        private Timeline_Card draggedCard;
        private TimelineCardLayout draggedLayout;

        private TimelineSlot originalSlot;
        private int originalSiblingIndex;

        private int activePointerId;
        private bool isDragging;

        public event Action DragStateChanged;

        public bool IsDragging => isDragging;

        public bool IsMovementLocked { get; private set; }

        public bool TryLockMovement()
        {
            if (!Application.isPlaying || IsDragging)
                return false;

            IsMovementLocked = true;
            return true;
        }

        public IReadOnlyList<TimelineSlot> Slots =>
            slots == null ? null : Array.AsReadOnly(slots);

        public Timeline_Card DraggedCard => draggedCard;

        public bool HasValidReferences =>
            drawer != null &&
            drawer.HasValidReferences &&
            cardSelection != null &&
            cardSelection.HasValidReferences &&
            dragLayer != null &&
            slots != null &&
            slots.Length > 0 &&
            dragLayer != drawer.CardsContainer;

        public int PlacedCardCount
        {
            get
            {
                int count = 0;

                if (slots == null)
                {
                    return count;
                }

                foreach (TimelineSlot slot in slots)
                {
                    if (slot != null && slot.IsOccupied)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        // Valida la configuración global de los destinos.
        public bool ValidateConfiguration(int expectedCount)
        {
            if (!HasValidReferences ||
                slots.Length != expectedCount ||
                !drawer.isActiveAndEnabled ||
                !cardSelection.isActiveAndEnabled ||
                !dragLayer.gameObject.activeInHierarchy)
            {
                return false;
            }

            HashSet<int> orders = new HashSet<int>();

            foreach (TimelineSlot slot in slots)
            {
                if (slot == null ||
                    !slot.isActiveAndEnabled ||
                    !slot.HasValidReferences ||
                    !slot.CardHolder.gameObject.activeInHierarchy ||
                    slot.SlotOrder > expectedCount ||
                    !orders.Add(slot.SlotOrder) ||
                    slot.CardHolder == dragLayer ||
                    slot.CardHolder == drawer.CardsContainer)
                {
                    return false;
                }
            }

            return true;
        }

        // Inicia el arrastre de una carta válida.
        public bool TryBeginDrag(
            Timeline_Card card,
            PointerEventData eventData)
        {
            if (!Application.isPlaying ||
                !isActiveAndEnabled ||
                !HasValidReferences ||
                IsDragging ||
                IsMovementLocked ||
                eventData == null ||
                eventData.button !=
                    PointerEventData.InputButton.Left)
            {
                return false;
            }

            if (card == null ||
                !card.isActiveAndEnabled ||
                !card.IsInitialized ||
                !card.HasValidReferences ||
                !card.View.IsInteractable ||
                !card.View.BlocksRaycasts)
            {
                return false;
            }

            TimelineCardLayout layout =
                card.GetComponent<TimelineCardLayout>();

            if (layout == null ||
                !layout.HasValidReferences)
            {
                return false;
            }

            TimelineSlot sourceSlot =
                FindOccupiedSlot(card);

            bool isInDrawer = drawer.ContainsCard(card);

            if (sourceSlot == null && !isInDrawer)
            {
                return false;
            }

            if (sourceSlot != null &&
                card.transform.parent != sourceSlot.CardHolder)
            {
                return false;
            }

            if (sourceSlot != null && isInDrawer)
            {
                return false;
            }

            if (!TryGetPointerPosition(
                    eventData,
                    out Vector2 pointerPosition))
            {
                return false;
            }

            if (!cardSelection.TrySelectCard(card))
            {
                return false;
            }

            int sourceIndex =
                card.transform.GetSiblingIndex();

            if (!layout.ApplyDragLayout(dragLayer))
            {
                return false;
            }

            if (sourceSlot != null &&
                !sourceSlot.TryReleaseCard(card))
            {
                layout.ApplySlotLayout(sourceSlot.CardHolder);

                return false;
            }

            draggedCard = card;
            draggedLayout = layout;

            originalSlot = sourceSlot;
            originalSiblingIndex = sourceIndex;

            activePointerId = eventData.pointerId;
            isDragging = true;

            card.View.SetAlpha(dragAlpha);
            card.View.SetBlocksRaycasts(false);
            card.View.SetInteractable(false);

            card.transform.SetAsLastSibling();

            draggedLayout.CardRect.anchoredPosition =
                pointerPosition;

            DragStateChanged?.Invoke();
            return true;
        }

        // Actualiza la posición de la carta arrastrada.
        public void UpdateDrag(
            Timeline_Card card,
            PointerEventData eventData)
        {
            if (!OwnsDrag(card, eventData))
            {
                return;
            }

            if (TryGetPointerPosition(
                    eventData,
                    out Vector2 pointerPosition))
            {
                draggedLayout.CardRect.anchoredPosition =
                    pointerPosition;
            }
        }

        // Finaliza el arrastre y evalúa todos los destinos.
        public void EndDrag(
            Timeline_Card card,
            PointerEventData eventData)
        {
            if (!OwnsDrag(card, eventData))
            {
                return;
            }

            TimelineSlot targetSlot =
                FindTargetSlot(eventData);

            bool placed = false;

            if (targetSlot != null)
            {
                placed = TryDropOnSlot(targetSlot);
            }
            else if (IsDrawerTarget(eventData))
            {
                placed = TryDropOnDrawer();
            }

            if (!placed)
            {
                RestoreOriginalLocation();
            }

            FinishDrag();
        }

        // Procesa un destino cronológico.
        private bool TryDropOnSlot(TimelineSlot targetSlot)
        {
            if (draggedCard == null ||
                targetSlot == null ||
                !targetSlot.isActiveAndEnabled ||
                !targetSlot.HasValidReferences)
            {
                return false;
            }

            // Si está vacío, colocar directamente.
            if (!targetSlot.IsOccupied)
            {
                return targetSlot.TryPlaceCard(draggedCard);
            }

            // Si está ocupado, desplazar o intercambiar.
            return TryReplaceOccupiedSlot(targetSlot);
        }

        // Procesa un destino ocupado.
        private bool TryReplaceOccupiedSlot(
            TimelineSlot targetSlot)
        {
            Timeline_Card displacedCard =
                targetSlot.CurrentCard;

            if (displacedCard == null ||
                displacedCard == draggedCard ||
                !displacedCard.isActiveAndEnabled ||
                !displacedCard.IsInitialized ||
                !displacedCard.HasValidReferences ||
                displacedCard.transform.parent !=
                    targetSlot.CardHolder)
            {
                return false;
            }

            // Validar los layouts antes de liberar el destino.
            if (!CanApplySlotLayout(
                    draggedCard,
                    targetSlot))
            {
                return false;
            }

            if (originalSlot != null)
            {
                // Intercambio entre espacios cronológicos.
                if (originalSlot == targetSlot ||
                    !originalSlot.CanAcceptCard(displacedCard) ||
                    !CanApplySlotLayout(
                        displacedCard,
                        originalSlot))
                {
                    return false;
                }
            }
            else
            {
                // Desplazamiento hacia el Gabetero.
                if (!drawer.CanAcceptCard(displacedCard) ||
                    !CanApplyDrawerLayout(displacedCard))
                {
                    return false;
                }
            }

            // Liberar la ocupación del destino.
            if (!targetSlot.TryReleaseCard(displacedCard))
            {
                return false;
            }

            // Mover primero la carta desplazada.
            bool displacedMoved;

            if (originalSlot != null)
            {
                displacedMoved =
                    originalSlot.TryPlaceCard(displacedCard);
            }
            else
            {
                displacedMoved =
                    drawer.TryReturnCard(displacedCard);
            }

            if (!displacedMoved)
            {
                RestoreDisplacedCard(
                    displacedCard,
                    targetSlot);

                return false;
            }

            // Colocar la carta arrastrada en el destino.
            if (!targetSlot.TryPlaceCard(draggedCard))
            {
                RestoreDisplacedCard(
                    displacedCard,
                    targetSlot);

                return false;
            }

            return true;
        }

        // Revierte el movimiento de la carta desplazada.
        private bool RestoreDisplacedCard(
            Timeline_Card displacedCard,
            TimelineSlot targetSlot)
        {
            if (displacedCard == null ||
                targetSlot == null)
            {
                return false;
            }

            // Liberar el origen si recibió la carta desplazada.
            if (originalSlot != null &&
                originalSlot.CurrentCard == displacedCard)
            {
                if (!originalSlot.TryReleaseCard(displacedCard))
                {
                    Debug.LogError(
                        "TimelineDragController: " +
                        "Failed to release displaced card.",
                        this);

                    return false;
                }
            }

            // Recuperar su espacio anterior.
            if (targetSlot.CurrentCard == displacedCard &&
                displacedCard.transform.parent ==
                    targetSlot.CardHolder)
            {
                return true;
            }

            if (targetSlot.TryPlaceCard(displacedCard))
            {
                return true;
            }

            Debug.LogError(
                "TimelineDragController: " +
                "Failed to restore displaced card.",
                this);

            // Recuperación alternativa.
            if (!drawer.TryReturnCard(displacedCard))
            {
                Debug.LogError(
                    "TimelineDragController: " +
                    "Displaced card fallback failed.",
                    this);
            }

            return false;
        }

        // Procesa la devolución al Gabetero.
        private bool TryDropOnDrawer()
        {
            if (draggedCard == null)
            {
                return false;
            }

            // Si salió del Gabetero, conservar su orden.
            if (originalSlot == null)
            {
                return drawer.TryReturnCard(
                    draggedCard,
                    originalSiblingIndex);
            }

            // Si salió de Timeline, agregar al final.
            return drawer.TryReturnCard(draggedCard);
        }

        // Valida el layout de un destino cronológico.
        // No modifica la carta ni la ocupación.
        private bool CanApplySlotLayout(
            Timeline_Card card,
            TimelineSlot slot)
        {
            if (card == null ||
                slot == null ||
                !slot.isActiveAndEnabled ||
                !slot.HasValidReferences ||
                !slot.CardHolder.gameObject.activeInHierarchy)
            {
                return false;
            }

            TimelineCardLayout layout =
                card.GetComponent<TimelineCardLayout>();

            if (layout == null ||
                !layout.HasValidReferences ||
                layout.SlotSize.x <= 0f ||
                layout.SlotSize.y <= 0f ||
                layout.SlotPadding < 0f)
            {
                return false;
            }

            RectTransform holder = slot.CardHolder;

            if (holder == card.transform ||
                holder.IsChildOf(card.transform))
            {
                return false;
            }

            Vector2 availableSize =
                holder.rect.size -
                Vector2.one * layout.SlotPadding * 2f;

            return availableSize.x > 0f &&
                   availableSize.y > 0f;
        }

        // Valida el layout del Gabetero.
        private bool CanApplyDrawerLayout(
            Timeline_Card card)
        {
            if (!drawer.CanAcceptCard(card))
            {
                return false;
            }

            TimelineCardLayout layout =
                card.GetComponent<TimelineCardLayout>();

            if (layout == null ||
                !layout.HasValidReferences ||
                layout.DrawerSize.x <= 0f ||
                layout.DrawerSize.y <= 0f)
            {
                return false;
            }

            RectTransform container =
                drawer.CardsContainer;

            return container != card.transform &&
                   !container.IsChildOf(card.transform);
        }

        // Cancela un arrastre interrumpido.
        public void CancelDrag(Timeline_Card card)
        {
            if (!IsDragging || draggedCard != card)
            {
                return;
            }

            RestoreOriginalLocation();

            FinishDrag();
        }

        // Comprueba que el evento pertenece al arrastre activo.
        private bool OwnsDrag(
            Timeline_Card card,
            PointerEventData eventData)
        {
            return IsDragging &&
                   draggedCard != null &&
                   draggedCard == card &&
                   eventData != null &&
                   eventData.pointerId == activePointerId;
        }

        // Busca el espacio que registra la carta como ocupante.
        private TimelineSlot FindOccupiedSlot(
            Timeline_Card card)
        {
            foreach (TimelineSlot slot in slots)
            {
                if (slot != null &&
                    slot.CurrentCard == card)
                {
                    return slot;
                }
            }

            return null;
        }

        // Identifica un destino cronológico registrado.
        private TimelineSlot FindTargetSlot(
            PointerEventData eventData)
        {
            GameObject target =
                eventData.pointerCurrentRaycast.gameObject;

            if (target == null)
            {
                return null;
            }

            TimelineSlot slot =
                target.GetComponentInParent<TimelineSlot>();

            if (slot == null ||
                !slot.HasValidReferences)
            {
                return null;
            }

            if (target.transform != slot.CardHolder &&
                !target.transform.IsChildOf(slot.CardHolder))
            {
                return null;
            }

            foreach (TimelineSlot registeredSlot in slots)
            {
                if (registeredSlot == slot)
                {
                    return slot;
                }
            }

            return null;
        }

        // Identifica el Gabetero como destino.
        private bool IsDrawerTarget(
            PointerEventData eventData)
        {
            if (eventData == null ||
                drawer == null ||
                !drawer.isActiveAndEnabled ||
                !drawer.HasValidReferences)
            {
                return false;
            }

            GameObject target =
                eventData.pointerCurrentRaycast.gameObject;

            if (target == null)
            {
                return false;
            }

            RectTransform container =
                drawer.CardsContainer;

            return target.transform == container ||
                   target.transform.IsChildOf(container);
        }

        // Convierte coordenadas de pantalla a DragLayer.
        private bool TryGetPointerPosition(
            PointerEventData eventData,
            out Vector2 position)
        {
            position = Vector2.zero;

            if (dragLayer == null || eventData == null)
            {
                return false;
            }

            if (!RectTransformUtility
                .ScreenPointToLocalPointInRectangle(
                    dragLayer,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPoint))
            {
                return false;
            }

            position = localPoint - dragLayer.rect.center;

            return true;
        }

        // Recupera la ubicación original de la carta.
        private bool RestoreOriginalLocation()
        {
            if (draggedCard == null)
            {
                return false;
            }

            bool restored;

            if (originalSlot != null)
            {
                restored =
                    originalSlot.TryPlaceCard(draggedCard);
            }
            else
            {
                restored = drawer.TryReturnCard(
                    draggedCard,
                    originalSiblingIndex);
            }

            if (!restored)
            {
                Debug.LogError(
                    "TimelineDragController: " +
                    "Failed to restore original card location.",
                    this);

                restored =
                    drawer.TryReturnCard(draggedCard);

                if (!restored)
                {
                    Debug.LogError(
                        "TimelineDragController: " +
                        "Fallback restoration failed.",
                        this);
                }
            }

            return restored;
        }

        // Restablece la interacción y limpia el arrastre.
        private void FinishDrag()
        {
            if (draggedCard != null &&
                draggedCard.View != null)
            {
                draggedCard.View.SetAlpha(1f);
                draggedCard.View.SetBlocksRaycasts(true);
                draggedCard.View.SetInteractable(true);
            }

            draggedCard = null;
            draggedLayout = null;

            originalSlot = null;
            originalSiblingIndex = -1;

            activePointerId = 0;
            isDragging = false;
            DragStateChanged?.Invoke();
        }

        private void OnDisable()
        {
            if (IsDragging)
            {
                RestoreOriginalLocation();
                FinishDrag();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && IsDragging)
            {
                CancelDrag(draggedCard);
            }
        }
    }
}