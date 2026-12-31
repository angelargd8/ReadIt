using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Game.Chapters.MaryIntro;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    public class TimelineCompletionController : MonoBehaviour
    {
        [Header("Component References")]
        [SerializeField]
        private TimelineValidationController validationController;

        [SerializeField]
        private TimelineCompletionUI completionUI;

        [Header("Scene Configuration")]
        [SerializeField]
        private string nextSceneName = "MaryIntro";

        public bool IsInitialized { get; private set; }

        public bool IsTransitioning { get; private set; }

        public bool HasValidReferences =>
            validationController != null &&
            validationController.gameObject == gameObject &&
            completionUI != null &&
            completionUI.gameObject == gameObject &&
            completionUI.HasValidReferences;

        private void OnEnable()
        {
            SubscribeEvents();

            if (IsInitialized)
            {
                SynchronizeCompletionState();
            }
        }

        private void OnDisable()
        {
            UnsubscribeEvents();

            if (completionUI != null)
            {
                completionUI.Hide();
            }
        }

        public bool TryInitialize()
        {
            if (!Application.isPlaying ||
                !isActiveAndEnabled ||
                !HasValidReferences ||
                !validationController.isActiveAndEnabled ||
                !completionUI.isActiveAndEnabled)
            {
                Debug.LogError(
                    "TimelineCompletionController: " +
                    "Invalid initialization configuration.",
                    this
                );

                return false;
            }

            if (IsInitialized)
                return true;

            SubscribeEvents();

            IsTransitioning = false;
            IsInitialized = true;

            SynchronizeCompletionState();

            Debug.Log(
                "TimelineCompletionController: " +
                "Initialized successfully.",
                this
            );

            return true;
        }

        private void SubscribeEvents()
        {
            UnsubscribeEvents();

            if (validationController != null)
            {
                validationController.Completed +=
                    HandleCompleted;
            }

            if (completionUI != null)
            {
                completionUI.ContinueRequested +=
                    HandleContinueRequested;
            }
        }

        private void UnsubscribeEvents()
        {
            if (validationController != null)
            {
                validationController.Completed -=
                    HandleCompleted;
            }

            if (completionUI != null)
            {
                completionUI.ContinueRequested -=
                    HandleContinueRequested;
            }
        }

        private void SynchronizeCompletionState()
        {
            if (!IsInitialized || !HasValidReferences)
                return;

            if (validationController.IsCompleted)
            {
                if (IsTransitioning)
                {
                    completionUI.Show();
                    completionUI.SetContinueInteractable(false);
                }
                else
                {
                    HandleCompleted();
                }
            }
            else
            {
                completionUI.Hide();
            }
        }

        private void HandleCompleted()
        {
            if (!IsInitialized ||
                !isActiveAndEnabled ||
                !HasValidReferences ||
                !validationController.IsCompleted ||
                IsTransitioning)
            {
                return;
            }

            if (completionUI.IsVisible)
            {
                completionUI.SetContinueInteractable(true);
                return;
            }

            if (!completionUI.Show())
            {
                Debug.LogError(
                    "TimelineCompletionController: " +
                    "Could not display CompletionPanel.",
                    this
                );

                return;
            }

            Debug.Log(
                "TimelineCompletionController: " +
                "CompletionPanel displayed successfully.",
                this
            );
        }

        private void HandleContinueRequested()
        {
            if (!Application.isPlaying ||
                !IsInitialized ||
                !isActiveAndEnabled ||
                !HasValidReferences ||
                !validationController.IsCompleted ||
                !completionUI.IsVisible ||
                IsTransitioning)
            {
                return;
            }

            IsTransitioning = true;

            completionUI.SetContinueInteractable(false);

            string targetScene = nextSceneName?.Trim();

            if (string.IsNullOrWhiteSpace(targetScene))
            {
                RestoreTransitionState(
                    "Next scene name is empty."
                );

                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(targetScene))
            {
                RestoreTransitionState(
                    $"Scene '{targetScene}' cannot be loaded."
                );

                return;
            }

            try
            {
                AsyncOperation loadOperation =
                    SceneManager.LoadSceneAsync(
                        targetScene,
                        LoadSceneMode.Single
                    );

                if (loadOperation == null)
                {
                    RestoreTransitionState(
                        $"Could not start loading '{targetScene}'."
                    );

                    return;
                }

                if (string.Equals(
                    targetScene,
                    "MaryIntro",
                    StringComparison.Ordinal))
                {
                    MaryIntroController.PrepareForTimelineReturn();
                }

                Debug.Log(
                    $"TimelineCompletionController: " +
                    $"Loading scene '{targetScene}'.",
                    this
                );
            }
            catch (Exception exception)
            {
                RestoreTransitionState(
                    $"Failed to start scene loading: " +
                    exception.Message
                );
            }
        }

        private void RestoreTransitionState(string error)
        {
            IsTransitioning = false;

            Debug.LogError(
                $"TimelineCompletionController: {error}",
                this
            );

            if (completionUI != null &&
                completionUI.isActiveAndEnabled &&
                validationController != null &&
                validationController.IsCompleted)
            {
                completionUI.Show();
                completionUI.SetContinueInteractable(true);
            }
        }
    }
}