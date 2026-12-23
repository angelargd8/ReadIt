using System;
using UnityEngine;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    public class TimelineValidationController : MonoBehaviour
    {
        [Header("Component References")]
        [SerializeField] private TimelineDragController dragController;
        [SerializeField] private TimelineControlsUI controlsUI;

        private Timeline_Manager manager;
        private int totalCount;
        private int stablePlacedCount;
        private Timeline_Card[] evaluatedDistribution;

        public event Action Completed;
        public bool IsInitialized { get; private set; }
        public bool IsCompleted { get; private set; }

        public bool CanInitialize(TimelineDragController expectedDrag, int expectedCount)
        {
            return isActiveAndEnabled && expectedCount > 0 &&
                dragController != null && dragController == expectedDrag &&
                dragController.isActiveAndEnabled &&
                dragController.ValidateConfiguration(expectedCount) &&
                controlsUI != null && controlsUI.isActiveAndEnabled &&
                controlsUI.HasValidReferences;
        }

        public bool TryInitialize(Timeline_Manager owner)
        {
            if (!Application.isPlaying || owner == null ||
                owner.gameObject != gameObject || !owner.IsInitialized ||
                owner.CardSpawner == null ||
                !CanInitialize(owner.DragController, owner.CardSpawner.ExpectedCardCount) ||
                dragController.IsDragging)
                return false;

            if (IsInitialized)
                return manager == owner;

            manager = owner;
            totalCount = owner.CardSpawner.ExpectedCardCount;
            stablePlacedCount = dragController.PlacedCardCount;
            evaluatedDistribution = null;
            IsCompleted = false;
            IsInitialized = true;
            controlsUI.ResetControls(totalCount);
            Subscribe();
            RefreshControls();
            Debug.Log("TimelineValidationController: Controls initialized.", this);
            return true;
        }

        private void OnEnable()
        {
            if (!IsInitialized) return;
            Subscribe();
            RefreshControls();
        }

        private void OnDisable()
        {
            if (dragController != null)
                dragController.DragStateChanged -= RefreshControls;
            if (controlsUI != null)
            {
                controlsUI.CheckRequested -= HandleCheckRequested;
                controlsUI.SetCheckInteractable(false);
            }
        }

        private void Subscribe()
        {
            dragController.DragStateChanged -= RefreshControls;
            dragController.DragStateChanged += RefreshControls;
            controlsUI.CheckRequested -= HandleCheckRequested;
            controlsUI.CheckRequested += HandleCheckRequested;
        }

        private void HandleCheckRequested()
        {
            if (!Application.isPlaying || !IsInitialized || IsCompleted ||
                !isActiveAndEnabled || manager == null || !manager.IsInitialized ||
                manager.CardSpawner == null || !manager.CardSpawner.HasSpawned ||
                dragController == null || !dragController.isActiveAndEnabled ||
                dragController.IsDragging || dragController.PlacedCardCount != totalCount ||
                controlsUI == null || !controlsUI.isActiveAndEnabled)
                return;

            if (!TimelineValidator.TryValidate(
                dragController.Slots, manager.CardSpawner.SpawnedCards,
                totalCount, out int incorrectCount, out string error))
            {
                Debug.LogError("TimelineValidator: " + error, this);
                return;
            }

            if (incorrectCount > 0)
            {
                CaptureEvaluatedDistribution();
                string label = GameLanguage.Choose("Cartas fuera de lugar", "Misplaced letters");
                controlsUI.SetFeedback($"{label}: {incorrectCount}");
                return;
            }

            if (!dragController.TryLockMovement())
            {
                Debug.LogError("TimelineValidationController: Could not lock movement.", this);
                return;
            }

            evaluatedDistribution = null;
            IsCompleted = true;
            controlsUI.SetFeedback(GameLanguage.Choose("¡La cronología es correcta!", "The timeline is correct!"));
            RefreshControls();
            Completed?.Invoke();
        }

        private void CaptureEvaluatedDistribution()
        {
            evaluatedDistribution = new Timeline_Card[totalCount];
            foreach (TimelineSlot slot in dragController.Slots)
                evaluatedDistribution[slot.SlotOrder - 1] = slot.CurrentCard;
        }

        private bool HasDistributionChanged()
        {
            if (evaluatedDistribution == null)
                return false;

            var slots = dragController.Slots;
            if (slots == null || slots.Count != totalCount)
                return true;

            foreach (TimelineSlot slot in slots)
            {
                if (slot == null || slot.SlotOrder < 1 ||
                    slot.SlotOrder > totalCount ||
                    evaluatedDistribution[slot.SlotOrder - 1] != slot.CurrentCard)
                    return true;
            }

            return false;
        }

        private void RefreshControls()
        {
            if (controlsUI == null) return;
            if (!IsInitialized || !isActiveAndEnabled || manager == null ||
                !manager.IsInitialized || dragController == null ||
                !dragController.isActiveAndEnabled)
            {
                controlsUI.SetCheckInteractable(false);
                return;
            }

            if (!dragController.IsDragging)
            {
                stablePlacedCount = dragController.PlacedCardCount;

                if (!IsCompleted && HasDistributionChanged())
                {
                    evaluatedDistribution = null;
                    controlsUI.ClearFeedback();
                }
            }

            controlsUI.SetPlacedCount(stablePlacedCount, totalCount);
            controlsUI.SetCheckInteractable(!IsCompleted &&
                !dragController.IsDragging && stablePlacedCount == totalCount);
        }
    }
}
