
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    public class TimelineCardSpawner : MonoBehaviour
    {
        [Header("Generation References")]

        [SerializeField]
        private Timeline_Card cardPrefab;

        [SerializeField]
        private TimelineCardCollection collection;

        [SerializeField]
        private RectTransform cardsContainer;

        [Header("Generation Configuration")]

        [Min(1)]
        [SerializeField]
        private int expectedCardCount = 10;

        private readonly List<Timeline_Card> spawnedCards =
            new List<Timeline_Card>();

        private bool hasSpawned;
        private bool isSpawning;

        public IReadOnlyList<Timeline_Card> SpawnedCards =>
            spawnedCards.AsReadOnly();

        public int SpawnedCount => spawnedCards.Count;

        public int ExpectedCardCount => expectedCardCount;

        public bool HasSpawned => hasSpawned;

        public bool IsSpawning => isSpawning;

        public bool HasValidReferences
        {
            get
            {
                if (cardPrefab == null ||
                    collection == null ||
                    cardsContainer == null)
                {
                    return false;
                }

                TimelineCardLayout layout =
                    cardPrefab.GetComponent<TimelineCardLayout>();

                return cardPrefab.HasValidReferences &&
                       layout != null &&
                       layout.HasValidReferences &&
                       cardPrefab.gameObject.activeSelf;
            }
        }

        // Generación aleatoria normal.
        public bool TrySpawnCards()
        {
            return TrySpawnCardsInternal(null);
        }

        // Generación reproducible para pruebas.
        public bool TrySpawnCards(int seed)
        {
            return TrySpawnCardsInternal(seed);
        }

        private bool TrySpawnCardsInternal(int? seed)
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning(
                    "TimelineCardSpawner: Generation requires Play Mode.",
                    this);

                return false;
            }

            if (hasSpawned ||
                isSpawning ||
                spawnedCards.Count > 0)
            {
                Debug.LogWarning(
                    "TimelineCardSpawner: Cards have already been generated.",
                    this);

                return false;
            }

            if (!ValidateGeneration())
            {
                return false;
            }

            isSpawning = true;

            try
            {
                List<TimelineCardData> shuffledCards =
                    seed.HasValue
                    ? TimelineCardShuffler.CreateShuffledList(
                        collection, seed.Value)
                    : TimelineCardShuffler.CreateShuffledList(
                        collection);

                foreach (TimelineCardData data in shuffledCards)
                {
                    if (!TryCreateCard(data))
                    {
                        Debug.LogError(
                            "TimelineCardSpawner: Card generation failed.",
                            this);

                        RemoveOwnedCards();

                        return false;
                    }
                }

                if (spawnedCards.Count != expectedCardCount)
                {
                    Debug.LogError(
                        "TimelineCardSpawner: Unexpected generated card count.",
                        this);

                    RemoveOwnedCards();

                    return false;
                }

                hasSpawned = true;

                Debug.Log(
                    $"TimelineCardSpawner: Generated " +
                    $"{SpawnedCount} cards successfully.",
                    this);

                return true;
            }
            catch (Exception exception)
            {
                RemoveOwnedCards();

                Debug.LogException(exception, this);

                return false;
            }
            finally
            {
                isSpawning = false;
            }
        }

        private bool ValidateGeneration()
        {
            if (!HasValidReferences)
            {
                Debug.LogError(
                    "TimelineCardSpawner: Invalid or missing references.",
                    this);

                return false;
            }

            if (!TimelineDataValidator.TryValidate(
                collection,
                expectedCardCount,
                out List<string> errors))
            {
                Debug.LogError(
                    "TimelineCardSpawner: Invalid collection.\n" +
                    string.Join("\n", errors),
                    this);

                return false;
            }

            // Evita mezclar cartas propias con objetos existentes.
            if (cardsContainer.childCount > 0)
            {
                Debug.LogWarning(
                    "TimelineCardSpawner: CardsContainer must be empty.",
                    this);

                return false;
            }

            return true;
        }

        private bool TryCreateCard(TimelineCardData data)
        {
            Timeline_Card card = Instantiate(
                cardPrefab,
                cardsContainer,
                false);

            // Registrar inmediatamente la instancia propia.
            spawnedCards.Add(card);

            card.name = $"TimelineCard_{data.CardId}";

            if (!card.Initialize(data))
            {
                return false;
            }

            TimelineCardLayout layout =
                card.GetComponent<TimelineCardLayout>();

            if (layout == null ||
                !layout.ApplyDrawerLayout(cardsContainer))
            {
                return false;
            }

            card.View.ResetVisualState();

            // Mantener el orden visual de la lista mezclada.
            card.transform.SetAsLastSibling();

            return true;
        }

        // Elimina exclusivamente las cartas propias.
        public void ClearSpawnedCards()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            if (isSpawning)
            {
                Debug.LogWarning(
                    "TimelineCardSpawner: Cannot clear during generation.",
                    this);

                return;
            }

            RemoveOwnedCards();
        }

        private void RemoveOwnedCards()
        {
            foreach (Timeline_Card card in spawnedCards)
            {
                if (card == null)
                {
                    continue;
                }

                card.gameObject.SetActive(false);

                Destroy(card.gameObject);
            }

            spawnedCards.Clear();

            hasSpawned = false;
        }

        private void OnDestroy()
        {
            if (Application.isPlaying)
            {
                RemoveOwnedCards();
            }
        }
    }
}
