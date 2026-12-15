using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Game.Systems.Dialogue.Data;
using Game.Systems.Dialogue.Events;
using Game.Systems.Dialogue.Interfaces;

namespace Game.Systems.Dialogue.Core
{
    public class DialogueService :
        MonoBehaviour, IDialogueService
    {
        [Header("Dependencies")]
        [SerializeField]
        private DialogueEventChannelsSO events;

        private readonly DialogueRunner runner =
            new DialogueRunner();

        private int sourceSceneHandle = -1;

        private bool isPublishing;
        private bool cancelPending;

        public bool IsDialogueActive =>
            runner.IsActive;

        public bool CanGoBack =>
            runner.CanGoBack;

        public int CurrentPage =>
            runner.CurrentPage;

        public DialogueData CurrentDialogue =>
            runner.CurrentDialogue;

        public DialogueNode CurrentNode =>
            runner.CurrentNode;

        #region Unity Lifecycle

        private void Awake()
        {
            if (events == null)
            {
                Debug.LogError(
                    "[Dialogue] Missing event channels.",
                    this
                );

                enabled = false;
                return;
            }

            Debug.Log("[Dialogue] Service initialized.");
        }

        private void OnEnable()
        {
            if (events == null)
                return;

            events.DialogueRequested +=
                HandleDialogueRequested;

            events.NextRequested += HandleNext;

            events.PreviousRequested += HandlePrevious;

            events.ChoiceRequested += HandleChoice;

            events.CancelRequested += CancelDialogue;

            SceneManager.sceneUnloaded +=
                HandleSceneUnloaded;
        }

        private void OnDisable()
        {
            if (events != null)
            {
                events.DialogueRequested -=
                    HandleDialogueRequested;

                events.NextRequested -= HandleNext;

                events.PreviousRequested -= HandlePrevious;

                events.ChoiceRequested -= HandleChoice;

                events.CancelRequested -= CancelDialogue;
            }

            SceneManager.sceneUnloaded -=
                HandleSceneUnloaded;

            CancelDialogue();
        }

        #endregion

        #region Dialogue Requests

        private void HandleDialogueRequested(
            DialogueData dialogue,
            int sceneHandle)
        {
            StartDialogue(dialogue, sceneHandle);
        }

        public bool RequestDialogue(DialogueData dialogue)
        {
            return StartDialogue(dialogue, -1);
        }

        private bool StartDialogue(
            DialogueData dialogue,
            int sceneHandle)
        {
            if (!isActiveAndEnabled ||
                isPublishing ||
                events == null)
            {
                return false;
            }

            if (runner.IsActive)
            {
                return RejectDialogue(
                    "Another dialogue is already active."
                );
            }

            if (dialogue == null)
            {
                return RejectDialogue(
                    "Dialogue data is missing."
                );
            }

            if (!dialogue.IsValid(out string error))
                return RejectDialogue(error);

            if (!runner.Start(dialogue))
            {
                return RejectDialogue(
                    "Unable to start dialogue."
                );
            }

            sourceSceneHandle = sceneHandle;
            cancelPending = false;

            PublishSafely(() =>
            {
                events.RaiseDialogueAccepted(dialogue);

                if (cancelPending)
                    return;

                events.RaiseDialogueStarted(dialogue);

                if (cancelPending)
                    return;

                Debug.Log(
                    $"[Dialogue] Started: {dialogue.DialogueName}"
                );

                PublishCurrentNode();
            });

            return true;
        }

        #endregion

        #region Navigation

        public bool Advance()
        {
            if (!isActiveAndEnabled ||
                isPublishing ||
                !runner.IsActive)
            {
                return false;
            }

            DialogueData dialogue =
                runner.CurrentDialogue;

            if (!runner.Advance())
                return false;

            if (!runner.IsActive)
            {
                sourceSceneHandle = -1;
                cancelPending = false;

                PublishSafely(() =>
                {
                    Debug.Log(
                        $"[Dialogue] Finished: {dialogue.DialogueName}"
                    );

                    events.RaiseDialogueFinished(dialogue);
                });
            }
            else
            {
                PublishCurrentNode();
            }

            return true;
        }

        public bool GoBack()
        {
            if (!isActiveAndEnabled || isPublishing)
                return false;

            if (!runner.GoBack())
                return false;

            PublishCurrentNode();

            return true;
        }

        public bool SelectChoice(string choiceId)
        {
            if (!isActiveAndEnabled || isPublishing)
                return false;

            if (!runner.SelectChoice(choiceId))
                return false;

            PublishCurrentNode();

            return true;
        }

        public void CancelDialogue()
        {
            if (!runner.IsActive)
                return;

            if (isPublishing)
            {
                cancelPending = true;
                return;
            }

            DialogueData dialogue =
                runner.CurrentDialogue;

            if (!runner.Cancel())
                return;

            sourceSceneHandle = -1;
            cancelPending = false;

            PublishSafely(() =>
            {
                Debug.Log(
                    $"[Dialogue] Cancelled: {dialogue.DialogueName}"
                );

                if (events != null)
                {
                    events.RaiseDialogueCancelled(dialogue);
                }
            });
        }

        #endregion

        #region Event Handlers

        private void HandleNext()
        {
            Advance();
        }

        private void HandlePrevious()
        {
            GoBack();
        }

        private void HandleChoice(string choiceId)
        {
            SelectChoice(choiceId);
        }

        private void HandleSceneUnloaded(Scene scene)
        {
            if (runner.IsActive &&
                scene.handle == sourceSceneHandle)
            {
                CancelDialogue();
            }
        }

        #endregion

        #region Notifications

        private void PublishCurrentNode()
        {
            if (!runner.IsActive || cancelPending)
                return;

            PublishSafely(() =>
            {
                Debug.Log(
                    $"[Dialogue] Node: {runner.CurrentNode.NodeId}" +
                    $" | Page: {runner.CurrentPage}" +
                    $" | CanGoBack: {runner.CanGoBack}"
                );

                events.RaiseNodeChanged(
                    runner.CurrentNode,
                    runner.CurrentPage,
                    runner.CanGoBack
                );
            });
        }

        private bool RejectDialogue(string reason)
        {
            PublishSafely(() =>
            {
                Debug.LogWarning(
                    $"[Dialogue] Rejected: {reason}",
                    this
                );

                if (events != null)
                {
                    events.RaiseDialogueRejected(reason);
                }
            });

            return false;
        }

        private void PublishSafely(Action notification)
        {
            bool previousPublishing = isPublishing;

            isPublishing = true;

            try
            {
                notification?.Invoke();
            }
            finally
            {
                isPublishing = previousPublishing;

                if (!isPublishing)
                {
                    ProcessPendingCancellation();
                }
            }
        }

        private void ProcessPendingCancellation()
        {
            if (!cancelPending)
                return;

            cancelPending = false;

            CancelDialogue();
        }

        #endregion
    }
}