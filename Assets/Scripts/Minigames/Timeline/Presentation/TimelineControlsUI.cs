using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    public class TimelineControlsUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TMP_Text placedCardsText;
        [SerializeField] private Button checkTimelineButton;
        [SerializeField] private TMP_Text feedbackText;

        public event Action CheckRequested;

        public bool HasValidReferences =>
            placedCardsText != null &&
            checkTimelineButton != null &&
            feedbackText != null &&
            placedCardsText != feedbackText;

        private void Awake()
        {
            if (!HasValidReferences)
            {
                Debug.LogError(
                    "TimelineControlsUI: Invalid or missing references.",
                    this
                );

                return;
            }

            SetCheckInteractable(false);
            ClearFeedback();
        }

        private void OnEnable()
        {
            if (checkTimelineButton != null)
            {
                checkTimelineButton.onClick.AddListener(
                    HandleCheckRequested
                );
            }
        }

        private void OnDisable()
        {
            if (checkTimelineButton != null)
            {
                checkTimelineButton.onClick.RemoveListener(
                    HandleCheckRequested
                );

                checkTimelineButton.interactable = false;
            }
        }

        public void SetPlacedCount(int placedCount, int totalCount)
        {
            if (!HasValidReferences)
                return;

            if (totalCount <= 0 ||
                placedCount < 0 ||
                placedCount > totalCount)
            {
                Debug.LogWarning(
                    "TimelineControlsUI: Invalid card count.",
                    this
                );

                return;
            }

            string label = GameLanguage.Choose("Cartas colocadas", "Letters placed");
            placedCardsText.text = $"{label}: {placedCount}/{totalCount}";
        }

        public void SetCheckInteractable(bool interactable)
        {
            if (checkTimelineButton == null)
                return;

            checkTimelineButton.interactable =
                interactable && isActiveAndEnabled &&
                HasValidReferences;
        }

        public void SetFeedback(string message)
        {
            if (feedbackText == null)
                return;

            feedbackText.text = message ?? string.Empty;
        }

        public void ClearFeedback()
        {
            SetFeedback(string.Empty);
        }

        public void ResetControls(int totalCount)
        {
            SetPlacedCount(0, totalCount);
            SetCheckInteractable(false);
            ClearFeedback();
        }

        private void HandleCheckRequested()
        {
            if (!isActiveAndEnabled ||
                !HasValidReferences ||
                !checkTimelineButton.IsInteractable())
            {
                return;
            }

            CheckRequested?.Invoke();
        }
    }
}
