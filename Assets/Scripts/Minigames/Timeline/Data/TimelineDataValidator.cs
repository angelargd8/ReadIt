
using System;
using System.Collections.Generic;

namespace Game.Minigames.Timeline
{
    public static class TimelineDataValidator
    {
        public static bool TryValidate(
            TimelineCardCollection collection,
            int expectedCardCount,
            out List<string> errors)
        {
            errors = new List<string>();

            // Validar la cantidad esperada.
            if (expectedCardCount < 1)
            {
                errors.Add(
                    "Expected card count must be greater than zero."
                );
            }

            // Validar que exista una colección.
            if (collection == null)
            {
                errors.Add("Timeline collection is not assigned.");
                return false;
            }

            if (expectedCardCount < 1)
            {
                return false;
            }

            IReadOnlyList<TimelineCardData> cards =
                collection.Cards;

            // Validar la cantidad de cartas.
            if (cards.Count != expectedCardCount)
            {
                errors.Add(
                    $"Expected {expectedCardCount} cards, " +
                    $"but found {cards.Count}."
                );
            }

            // Registrar referencias, identificadores y órdenes.
            HashSet<TimelineCardData> uniqueCards =
                new HashSet<TimelineCardData>();

            HashSet<string> uniqueIds =
                new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase
                );

            HashSet<int> uniqueOrders =
                new HashSet<int>();

            Dictionary<int, TimelineCardData> cardsByOrder =
                new Dictionary<int, TimelineCardData>();

            // Validar individualmente cada carta.
            for (int i = 0; i < cards.Count; i++)
            {
                TimelineCardData card = cards[i];

                if (card == null)
                {
                    errors.Add(
                        $"Card reference at index {i} is null."
                    );

                    continue;
                }

                string cardLabel =
                    $"Card '{card.name}' at index {i}";

                // Detectar referencias repetidas.
                if (!uniqueCards.Add(card))
                {
                    errors.Add(
                        $"{cardLabel}: duplicate card reference."
                    );
                }

                // Validar identificador.
                if (string.IsNullOrWhiteSpace(card.CardId))
                {
                    errors.Add(
                        $"{cardLabel}: CardId is empty."
                    );
                }
                else if (!uniqueIds.Add(card.CardId.Trim()))
                {
                    errors.Add(
                        $"{cardLabel}: duplicate CardId " +
                        $"'{card.CardId}'."
                    );
                }

                // Validar título.
                if (string.IsNullOrWhiteSpace(card.Title))
                {
                    errors.Add(
                        $"{cardLabel}: Title is empty."
                    );
                }

                // Validar descripción.
                if (string.IsNullOrWhiteSpace(card.Description))
                {
                    errors.Add(
                        $"{cardLabel}: Description is empty."
                    );
                }

                // Validar año histórico.
                if (card.HistoricalYear < 1)
                {
                    errors.Add(
                        $"{cardLabel}: invalid HistoricalYear " +
                        $"{card.HistoricalYear}."
                    );
                }

                // Validar orden cronológico.
                int order = card.ChronologicalOrder;

                if (order < 1 || order > expectedCardCount)
                {
                    errors.Add(
                        $"{cardLabel}: ChronologicalOrder " +
                        $"{order} is outside the valid range " +
                        $"1-{expectedCardCount}."
                    );
                }

                // Detectar órdenes repetidos.
                if (!uniqueOrders.Add(order))
                {
                    errors.Add(
                        $"{cardLabel}: duplicate " +
                        $"ChronologicalOrder {order}."
                    );
                }
                else if (order >= 1 &&
                         order <= expectedCardCount)
                {
                    cardsByOrder.Add(order, card);
                }
            }

            // Detectar posiciones cronológicas faltantes.
            for (int order = 1;
                 order <= expectedCardCount;
                 order++)
            {
                if (!cardsByOrder.ContainsKey(order))
                {
                    errors.Add(
                        $"Missing ChronologicalOrder {order}."
                    );
                }
            }

            // Validar la secuencia de años históricos.
            TimelineCardData previousCard = null;

            for (int order = 1;
                 order <= expectedCardCount;
                 order++)
            {
                if (!cardsByOrder.TryGetValue(
                    order, out TimelineCardData currentCard))
                {
                    continue;
                }

                // Evitar comparar años que ya son inválidos.
                if (currentCard.HistoricalYear < 1)
                {
                    continue;
                }

                if (previousCard != null &&
                    currentCard.HistoricalYear <
                    previousCard.HistoricalYear)
                {
                    errors.Add(
                        $"Historical years are out of order: " +
                        $"order {previousCard.ChronologicalOrder} " +
                        $"({previousCard.HistoricalYear}) and " +
                        $"order {currentCard.ChronologicalOrder} " +
                        $"({currentCard.HistoricalYear})."
                    );
                }

                previousCard = currentCard;
            }

            // La colección es válida si no existen errores.
            return errors.Count == 0;
        }
    }
}