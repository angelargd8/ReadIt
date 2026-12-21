
#if UNITY_EDITOR

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Minigames.Timeline
{
    public class TimelineCardSpawnerTest : MonoBehaviour
    {
        [Header("Test References")]

        [SerializeField]
        private TimelineCardSpawner spawner;

        [SerializeField]
        private TimelineCardCollection collection;

        [SerializeField]
        private RectTransform cardsContainer;

        [SerializeField]
        private RectTransform firstCardHolder;

        [SerializeField]
        private RectTransform dragLayer;

        private int passed;
        private int failed;

        private bool isRunning;

        [ContextMenu("Run Spawner Tests")]
        private void RunSpawnerTests()
        {
            if (!CanRun())
            {
                return;
            }

            if (spawner.HasSpawned ||
                spawner.SpawnedCount != 0 ||
                cardsContainer.childCount != 0)
            {
                Debug.LogWarning(
                    "Clear existing cards before running tests.",
                    this);

                return;
            }

            StartCoroutine(ExecuteTests());
        }

        private IEnumerator ExecuteTests()
        {
            isRunning = true;

            passed = 0;
            failed = 0;

            GameObject foreignObject = null;
            TimelineCardCollection invalidCollection = null;

            TimelineCardLayout prefabLayout = null;

            Vector2 originalDrawerSize = Vector2.zero;

            bool drawerSizeChanged = false;

            TimelineCardData[] original =
                collection.Cards.ToArray();

            var originalContent = original.Select(card => new
            {
                card.CardId,
                card.Title,
                card.Description,
                card.HistoricalYear,
                card.ChronologicalOrder
            }).ToArray();

            try
            {
                // 1-5: Estado inicial.
                Check(
                    "Spawner references are valid",
                    spawner.HasValidReferences);

                Check(
                    "Expected card count is ten",
                    spawner.ExpectedCardCount == 10);

                Check(
                    "Initial generation state is false",
                    !spawner.HasSpawned &&
                    !spawner.IsSpawning);

                Check(
                    "Initial registry is empty",
                    spawner.SpawnedCount == 0);

                Check(
                    "Original collection is valid",
                    TimelineDataValidator.TryValidate(
                        collection, 10, out _));

                // 6-17: Primera generación.
                const int seed = 12345;

                List<TimelineCardData> expected =
                    TimelineCardShuffler.CreateShuffledList(
                        collection, seed);

                bool generated =
                    spawner.TrySpawnCards(seed);

                Check(
                    "Seeded generation succeeds",
                    generated);

                if (!generated)
                {
                    yield break;
                }

                RefreshLayout();

                Timeline_Card[] firstGeneration =
                    spawner.SpawnedCards.ToArray();

                Check(
                    "Exactly ten cards are registered",
                    spawner.SpawnedCount == 10);

                Check(
                    "Exactly ten drawer children exist",
                    cardsContainer.childCount == 10);

                Check(
                    "Generation state is correct",
                    spawner.HasSpawned &&
                    !spawner.IsSpawning);

                Check(
                    "All cards are initialized",
                    firstGeneration.All(
                        card => card != null &&
                                card.IsInitialized));

                Check(
                    "All historical references are preserved",
                    new HashSet<TimelineCardData>(
                        firstGeneration.Select(card => card.Data))
                        .SetEquals(original));

                Check(
                    "All historical IDs are unique",
                    firstGeneration.Select(card => card.CardId)
                        .Distinct().Count() == 10);

                Check(
                    "All instances are unique",
                    new HashSet<Timeline_Card>(
                        firstGeneration).Count == 10);

                Check(
                    "Seeded distribution is correct",
                    firstGeneration.Select(card => card.Data)
                        .SequenceEqual(expected));

                Check(
                    "Sibling order matches registry order",
                    firstGeneration.Select(
                        card => card.transform.GetSiblingIndex())
                        .SequenceEqual(Enumerable.Range(0, 10)));

                Check(
                    "All drawer layouts are correct",
                    firstGeneration.All(IsDrawerLayoutCorrect));

                Check(
                    "All visual states are default",
                    firstGeneration.All(IsDefaultVisualState));

                // 18-20: Prevención de duplicados.
                Check(
                    "Duplicate generation is rejected",
                    !spawner.TrySpawnCards());

                Check(
                    "Duplicate request preserves card count",
                    spawner.SpawnedCount == 10 &&
                    cardsContainer.childCount == 10);

                Check(
                    "Duplicate request preserves instances",
                    spawner.SpawnedCards.SequenceEqual(
                        firstGeneration));

                // 21-25: Protección y limpieza de instancias.
                Timeline_Card first = firstGeneration[0];
                Timeline_Card second = firstGeneration[1];

                Canvas.ForceUpdateCanvases();

                bool movedToSlot = first
                    .GetComponent<TimelineCardLayout>()
                    .ApplySlotLayout(firstCardHolder);

                bool movedToDrag = second
                    .GetComponent<TimelineCardLayout>()
                    .ApplyDragLayout(dragLayer);

                Check(
                    "Registry survives container changes",
                    movedToSlot &&
                    movedToDrag &&
                    spawner.SpawnedCards.SequenceEqual(
                        firstGeneration));

                foreignObject = new GameObject(
                    "ForeignObject_Test",
                    typeof(RectTransform));

                foreignObject.transform.SetParent(
                    cardsContainer, false);

                spawner.ClearSpawnedCards();

                yield return null;

                Check(
                    "Clear resets generation state",
                    !spawner.HasSpawned &&
                    !spawner.IsSpawning &&
                    spawner.SpawnedCount == 0);

                Check(
                    "Clear destroys all owned instances",
                    firstGeneration.All(card => card == null) &&
                    firstCardHolder.childCount == 0 &&
                    dragLayer.childCount == 0);

                Check(
                    "Foreign object survives cleanup",
                    foreignObject != null &&
                    foreignObject.transform.parent ==
                        cardsContainer);

                Check(
                    "Occupied container rejects generation",
                    !spawner.TrySpawnCards() &&
                    spawner.SpawnedCount == 0 &&
                    cardsContainer.childCount == 1 &&
                    foreignObject != null);

                Destroy(foreignObject);

                yield return null;

                foreignObject = null;

                // 26-29: Regeneración reproducible.
                bool regenerated =
                    spawner.TrySpawnCards(seed);

                Check(
                    "Generation succeeds after cleanup",
                    regenerated);

                if (!regenerated)
                {
                    yield break;
                }

                RefreshLayout();

                Check(
                    "Same seed reproduces distribution",
                    spawner.SpawnedCards
                        .Select(card => card.Data)
                        .SequenceEqual(expected));

                Check(
                    "Regeneration creates new valid instances",
                    spawner.SpawnedCount == 10 &&
                    firstGeneration.All(card => card == null) &&
                    spawner.SpawnedCards.All(
                        card => card != null &&
                                card.IsInitialized));

                Check(
                    "Regenerated layouts are correct",
                    spawner.SpawnedCards.All(
                        IsDrawerLayoutCorrect));

                spawner.ClearSpawnedCards();

                yield return null;

                // 30-32: Referencias y colección inválidas.
                SetObjectReference("collection", null);

                Check(
                    "Missing collection is rejected",
                    !spawner.HasValidReferences &&
                    !spawner.TrySpawnCards() &&
                    spawner.SpawnedCount == 0 &&
                    cardsContainer.childCount == 0);

                SetObjectReference("collection", collection);

                invalidCollection =
                    ScriptableObject.CreateInstance<
                        TimelineCardCollection>();

                SetObjectReference(
                    "collection", invalidCollection);

                Check(
                    "Invalid collection is rejected",
                    !spawner.TrySpawnCards() &&
                    spawner.SpawnedCount == 0 &&
                    cardsContainer.childCount == 0);

                SetObjectReference("collection", collection);

                Check(
                    "Original references are restored",
                    spawner.HasValidReferences);

                // 33-35: Fallo después de instanciar.
                SerializedObject serializedSpawner =
                    new SerializedObject(spawner);

                Timeline_Card originalPrefab =
                    serializedSpawner
                        .FindProperty("cardPrefab")
                        .objectReferenceValue as Timeline_Card;

                // Usar una copia temporal, no modificar el prefab.
                Timeline_Card temporaryPrefab = Instantiate(
                    originalPrefab, transform, false);

                try
                {
                    prefabLayout = temporaryPrefab
                        .GetComponent<TimelineCardLayout>();

                    originalDrawerSize =
                        prefabLayout.DrawerSize;

                    SerializedObject serializedLayout =
                        new SerializedObject(prefabLayout);

                    serializedLayout
                        .FindProperty("drawerSize")
                        .vector2Value = Vector2.zero;

                    serializedLayout
                        .ApplyModifiedPropertiesWithoutUndo();

                    drawerSizeChanged = true;

                    SetObjectReference(
                        "cardPrefab", temporaryPrefab);

                    Check(
                        "Invalid drawer dimensions reject generation",
                        !spawner.TrySpawnCards(seed));

                    yield return null;

                    Check(
                        "Failed generation leaves no owned cards",
                        spawner.SpawnedCount == 0 &&
                        cardsContainer.childCount == 0);

                    Check(
                        "Failed generation resets state",
                        !spawner.HasSpawned &&
                        !spawner.IsSpawning);
                }
                finally
                {
                    SetObjectReference(
                        "cardPrefab", originalPrefab);

                    if (temporaryPrefab != null)
                    {
                        Destroy(temporaryPrefab.gameObject);
                    }

                    drawerSizeChanged = false;
                    prefabLayout = null;
                }

                yield return null;

                // 36-40: Recuperación y protección de datos.
                Check(
                    "Normal generation succeeds after failure",
                    spawner.TrySpawnCards() &&
                    spawner.SpawnedCount == 10);

                Check(
                    "Original collection order is unchanged",
                    collection.Cards.SequenceEqual(original));

                bool contentPreserved = true;

                for (int i = 0; i < original.Length; i++)
                {
                    TimelineCardData card = original[i];

                    var snapshot = originalContent[i];

                    contentPreserved &=
                        card.CardId == snapshot.CardId &&
                        card.Title == snapshot.Title &&
                        card.Description == snapshot.Description &&
                        card.HistoricalYear ==
                            snapshot.HistoricalYear &&
                        card.ChronologicalOrder ==
                            snapshot.ChronologicalOrder;
                }

                Check(
                    "All historical content is unchanged",
                    contentPreserved);

                Check(
                    "Final historical collection remains valid",
                    TimelineDataValidator.TryValidate(
                        collection, 10, out _));

                spawner.ClearSpawnedCards();

                yield return null;

                Check(
                    "Final containers and registry are empty",
                    cardsContainer.childCount == 0 &&
                    firstCardHolder.childCount == 0 &&
                    dragLayer.childCount == 0 &&
                    spawner.SpawnedCount == 0 &&
                    !spawner.HasSpawned &&
                    !spawner.IsSpawning);
            }
            finally
            {
                // Restaurar referencias y eliminar recursos temporales.
                SetObjectReference("collection", collection);

                if (drawerSizeChanged && prefabLayout != null)
                {
                    SerializedObject serializedLayout =
                        new SerializedObject(prefabLayout);

                    serializedLayout
                        .FindProperty("drawerSize")
                        .vector2Value = originalDrawerSize;

                    serializedLayout
                        .ApplyModifiedPropertiesWithoutUndo();
                }

                spawner.ClearSpawnedCards();

                if (foreignObject != null)
                {
                    Destroy(foreignObject);
                }

                if (invalidCollection != null)
                {
                    Destroy(invalidCollection);
                }

                isRunning = false;

                Debug.Log(
                    $"Spawner tests completed: " +
                    $"{passed} passed, {failed} failed.",
                    this);
            }
        }

        private bool CanRun()
        {
            if (!Application.isPlaying || isRunning)
            {
                return false;
            }

            if (spawner == null ||
                collection == null ||
                cardsContainer == null ||
                firstCardHolder == null ||
                dragLayer == null)
            {
                Debug.LogError(
                    "Missing spawner test references.", this);

                return false;
            }

            if (!TimelineDataValidator.TryValidate(
                collection, 10, out _))
            {
                Debug.LogError(
                    "Invalid original test collection.", this);

                return false;
            }

            return true;
        }

        private void SetObjectReference(
            string propertyName,
            Object value)
        {
            SerializedObject serializedSpawner =
                new SerializedObject(spawner);

            serializedSpawner
                .FindProperty(propertyName)
                .objectReferenceValue = value;

            serializedSpawner
                .ApplyModifiedPropertiesWithoutUndo();
        }

        private bool IsDrawerLayoutCorrect(Timeline_Card card)
        {
            if (card == null)
            {
                return false;
            }

            TimelineCardLayout layout =
                card.GetComponent<TimelineCardLayout>();

            return layout != null &&
                   layout.CurrentMode ==
                       TimelineCardLayout.LayoutMode.Drawer &&
                   card.transform.parent == cardsContainer &&
                   Vector2.Distance(
                       layout.CardRect.rect.size,
                       new Vector2(120f, 88f)) < 0.1f;
        }

        private static bool IsDefaultVisualState(
            Timeline_Card card)
        {
            return card != null &&
                   !card.View.IsSelected &&
                   Mathf.Approximately(card.View.Alpha, 1f) &&
                   card.View.BlocksRaycasts &&
                   card.View.IsInteractable;
        }

        private void RefreshLayout()
        {
            Canvas.ForceUpdateCanvases();

            LayoutRebuilder.ForceRebuildLayoutImmediate(
                cardsContainer);

            Canvas.ForceUpdateCanvases();
        }

        private void Check(string testName, bool condition)
        {
            if (condition)
            {
                passed++;

                Debug.Log($"PASS — {testName}", this);
            }
            else
            {
                failed++;

                Debug.LogError($"FAIL — {testName}", this);
            }
        }

        [ContextMenu("Spawn Random Cards")]
        private void SpawnRandomCards()
        {
            if (!CanRun())
            {
                return;
            }

            if (spawner.TrySpawnCards())
            {
                RefreshLayout();

                LogDistribution();
            }
        }

        [ContextMenu("Spawn Seeded Cards")]
        private void SpawnSeededCards()
        {
            if (!CanRun())
            {
                return;
            }

            if (spawner.TrySpawnCards(12345))
            {
                RefreshLayout();

                LogDistribution();
            }
        }

        [ContextMenu("Log Distribution")]
        private void LogDistribution()
        {
            if (!CanRun())
            {
                return;
            }

            Debug.Log(
                $"Registered cards: {spawner.SpawnedCount}",
                this);

            for (int i = 0; i < spawner.SpawnedCount; i++)
            {
                Timeline_Card card =
                    spawner.SpawnedCards[i];

                if (card == null)
                {
                    continue;
                }

                Debug.Log(
                    $"Position: {i + 1} | " +
                    $"ID: {card.CardId} | " +
                    $"Title: {card.Title} | " +
                    $"Year: {card.HistoricalYear} | " +
                    $"Order: {card.ChronologicalOrder}",
                    card);
            }

            Debug.Log("Distribution logged.", this);
        }

        [ContextMenu("Clear Spawned Cards")]
        private void ClearSpawnedCards()
        {
            if (!CanRun())
            {
                return;
            }

            spawner.ClearSpawnedCards();

            Debug.Log("Spawned cards cleared.", this);
        }
    }
}

#endif