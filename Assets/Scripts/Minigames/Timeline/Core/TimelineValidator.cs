using System;
using System.Collections.Generic;

namespace Game.Minigames.Timeline
{
    public static class TimelineValidator
    {
        public static bool TryValidate(
            IReadOnlyList<TimelineSlot> slots,
            IReadOnlyList<Timeline_Card> spawnedCards,
            int expectedCount,
            out int incorrectCount,
            out string error)
        {
            incorrectCount = 0;
            error = string.Empty;

            if (expectedCount <= 0 || slots == null ||
                spawnedCards == null ||
                slots.Count != expectedCount ||
                spawnedCards.Count != expectedCount)
            {
                error = "Invalid slot or card count.";
                return false;
            }

            var registeredCards =
                new HashSet<Timeline_Card>();

            var cardIds =
                new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

            var cardOrders = new HashSet<int>();

            foreach (Timeline_Card card in spawnedCards)
            {
                if (card == null ||
                    !card.isActiveAndEnabled ||
                    !card.IsInitialized ||
                    !card.HasValidReferences ||
                    string.IsNullOrWhiteSpace(card.CardId) ||
                    card.ChronologicalOrder < 1 ||
                    card.ChronologicalOrder > expectedCount ||
                    !registeredCards.Add(card) ||
                    !cardIds.Add(card.CardId.Trim()) ||
                    !cardOrders.Add(card.ChronologicalOrder))
                {
                    error = "Invalid or duplicate registered card.";
                    return false;
                }
            }

            var slotOrders = new HashSet<int>();

            var occupiedCards =
                new HashSet<Timeline_Card>();

            int errors = 0;

            foreach (TimelineSlot slot in slots)
            {
                if (slot == null ||
                    !slot.isActiveAndEnabled ||
                    !slot.HasValidReferences ||
                    !slot.CardHolder.gameObject.activeInHierarchy ||
                    slot.SlotOrder < 1 ||
                    slot.SlotOrder > expectedCount ||
                    !slotOrders.Add(slot.SlotOrder))
                {
                    error = "Invalid or duplicate slot.";
                    return false;
                }

                Timeline_Card card = slot.CurrentCard;

                if (card == null ||
                    !registeredCards.Contains(card) ||
                    !occupiedCards.Add(card) ||
                    card.transform.parent != slot.CardHolder ||
                    slot.CardHolder.childCount != 1)
                {
                    error = "Invalid or incomplete slot occupancy.";
                    return false;
                }

                if (slot.SlotOrder != card.ChronologicalOrder)
                {
                    errors++;
                }
            }

            incorrectCount = errors;

            return true;
        }
    }
}