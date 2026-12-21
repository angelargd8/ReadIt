using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    public class TimelineCompletionUI : MonoBehaviour
    {
        [Header("Component References")]
        [SerializeField]
        private GameObject completionPanel;

        [SerializeField]
        private Button continueButton;

        public event Action ContinueRequested;

        public bool HasValidReferences =>
            completionPanel != null &&
            continueButton != null &&
            completionPanel != gameObject &&
            !transform.IsChildOf(completionPanel.transform) &&
            continueButton.transform.IsChildOf(
                completionPanel.transform
            );

        public bool IsVisible =>
            completionPanel != null &&
            completionPanel.activeInHierarchy;

        private void Awake()
        {
            if (!HasValidReferences)
            {
                Debug.LogError(
                    "TimelineCompletionUI: Invalid references.",
                    this
                );

                return;
            }

            Hide();
        }

        private void OnEnable()
        {
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(
                    HandleContinueRequested
                );
            }
        }

        private void OnDisable()
        {
            if (continueButton != null)
            {
                continueButton.onClick.RemoveListener(
                    HandleContinueRequested
                );

                continueButton.interactable = false;
            }
        }

        public bool Show()
        {
            if (!isActiveAndEnabled || !HasValidReferences)
                return false;

            completionPanel.SetActive(true);

            SetContinueInteractable(true);

            return IsVisible;
        }

        public void Hide()
        {
            SetContinueInteractable(false);

            if (HasValidReferences)
            {
                completionPanel.SetActive(false);
            }
        }

        public void SetContinueInteractable(bool interactable)
        {
            if (continueButton == null)
                return;

            continueButton.interactable =
                interactable &&
                HasValidReferences &&
                isActiveAndEnabled &&
                IsVisible;
        }

        private void HandleContinueRequested()
        {
            if (!isActiveAndEnabled ||
                !HasValidReferences ||
                !IsVisible ||
                !continueButton.IsInteractable())
            {
                return;
            }

            ContinueRequested?.Invoke();
        }
    }
}