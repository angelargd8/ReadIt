using UnityEngine;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class TimelineSlot : MonoBehaviour
    {
        [Header("Slot Configuration")]

        [SerializeField]
        [Min(1)]
        private int slotOrder = 1;

        [Header("Component References")]

        [SerializeField]
        private RectTransform cardHolder;

        private Timeline_Card currentCard;

        public int SlotOrder => slotOrder;

        public RectTransform CardHolder => cardHolder;

        public Timeline_Card CurrentCard => currentCard;

        public bool IsOccupied => currentCard != null;

        public bool HasValidReferences =>
            slotOrder > 0 &&
            cardHolder != null &&
            cardHolder.gameObject != gameObject &&
            cardHolder.IsChildOf(transform);

        private void Awake()
        {
            if (!HasValidReferences)
            {
                Debug.LogError(
                    $"TimelineSlot: Invalid configuration in {name}.",
                    this);
            }
        }

        // Comprueba si el espacio puede recibir una carta.
        public bool CanAcceptCard(Timeline_Card card)
        {
            return isActiveAndEnabled &&
                   HasValidReferences &&
                   cardHolder.gameObject.activeInHierarchy &&
                   !IsOccupied &&
                   card != null &&
                   card.isActiveAndEnabled &&
                   card.IsInitialized &&
                   card.HasValidReferences;
        }

        // Coloca una carta en un espacio vacío.
        public bool TryPlaceCard(Timeline_Card card)
        {
            if (!Application.isPlaying ||
                !CanAcceptCard(card))
            {
                return false;
            }

            // Evitar registrar una carta que todavía pertenece
            // físicamente a otro espacio cronológico.
            TimelineSlot sourceSlot =
                card.GetComponentInParent<TimelineSlot>();

            if (sourceSlot != null &&
                sourceSlot != this &&
                sourceSlot.CurrentCard == card)
            {
                return false;
            }

            TimelineCardLayout cardLayout =
                card.GetComponent<TimelineCardLayout>();

            if (cardLayout == null ||
                !cardLayout.HasValidReferences)
            {
                return false;
            }

            // Aplicar primero la presentación visual.
            if (!cardLayout.ApplySlotLayout(cardHolder))
            {
                return false;
            }

            // Registrar la ocupación después de mover la carta.
            currentCard = card;

            return true;
        }

        // Libera la ocupación lógica del espacio.
        public bool TryReleaseCard(Timeline_Card card)
        {
            if (!Application.isPlaying ||
                card == null ||
                !IsOccupied ||
                currentCard != card)
            {
                return false;
            }

            currentCard = null;

            return true;
        }
    }
}