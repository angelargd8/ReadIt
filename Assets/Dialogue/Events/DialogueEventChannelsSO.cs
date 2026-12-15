
using System;
using UnityEngine;
using Game.Systems.Dialogue.Data;

namespace Game.Systems.Dialogue.Events
{
    [CreateAssetMenu(
        fileName = "DialogueEventChannels",
        menuName = "ReadIt/Events/Dialogue Event Channels")]
    public class DialogueEventChannelsSO : ScriptableObject
    {
        #region Requests

        public event Action<DialogueData, int>
            DialogueRequested;

        public event Action NextRequested;

        public event Action PreviousRequested;

        public event Action<string> ChoiceRequested;

        public event Action CancelRequested;

        public void RequestDialogue(
            DialogueData dialogue,
            int sourceSceneHandle = -1)
        {
            DialogueRequested?.Invoke(
                dialogue,
                sourceSceneHandle
            );
        }

        public void RequestNext()
        {
            NextRequested?.Invoke();
        }

        public void RequestPrevious()
        {
            PreviousRequested?.Invoke();
        }

        public void RequestChoice(string choiceId)
        {
            ChoiceRequested?.Invoke(choiceId);
        }

        public void RequestCancel()
        {
            CancelRequested?.Invoke();
        }

        #endregion

        #region Validation Results

        public event Action<DialogueData>
            DialogueAccepted;

        public event Action<string>
            DialogueRejected;

        public void RaiseDialogueAccepted(
            DialogueData dialogue)
        {
            DialogueAccepted?.Invoke(dialogue);
        }

        public void RaiseDialogueRejected(string reason)
        {
            DialogueRejected?.Invoke(reason);
        }

        #endregion

        #region Lifecycle Events

        public event Action<DialogueData>
            DialogueStarted;

        public event Action<DialogueNode, int, bool>
            DialogueNodeChanged;

        public event Action<DialogueData>
            DialogueFinished;

        public event Action<DialogueData>
            DialogueCancelled;

        public void RaiseDialogueStarted(
            DialogueData dialogue)
        {
            DialogueStarted?.Invoke(dialogue);
        }

        public void RaiseNodeChanged(
            DialogueNode node,
            int currentPage,
            bool canGoBack)
        {
            DialogueNodeChanged?.Invoke(
                node,
                currentPage,
                canGoBack
            );
        }

        public void RaiseDialogueFinished(
            DialogueData dialogue)
        {
            DialogueFinished?.Invoke(dialogue);
        }

        public void RaiseDialogueCancelled(
            DialogueData dialogue)
        {
            DialogueCancelled?.Invoke(dialogue);
        }

        #endregion
    }
}