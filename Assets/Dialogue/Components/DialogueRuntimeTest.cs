using UnityEngine;
using Game.Systems.Dialogue.Data;
using Game.Systems.Dialogue.Events;

namespace Game.Systems.Dialogue.Components
{
    public class DialogueRuntimeTest : MonoBehaviour
    {
        [SerializeField]
        private DialogueEventChannelsSO events;

        [SerializeField]
        private DialogueData dialogue;

        [SerializeField]
        private string choiceId;

        [ContextMenu("01 - Start Dialogue")]
        public void StartDialogue()
        {
            if (!Application.isPlaying || events == null)
                return;

            events.RequestDialogue(
                dialogue,
                gameObject.scene.handle
            );
        }

        [ContextMenu("02 - Next")]
        public void Next()
        {
            if (Application.isPlaying && events != null)
                events.RequestNext();
        }

        [ContextMenu("03 - Previous")]
        public void Previous()
        {
            if (Application.isPlaying && events != null)
                events.RequestPrevious();
        }

        [ContextMenu("04 - Select Choice")]
        public void SelectChoice()
        {
            if (Application.isPlaying && events != null)
                events.RequestChoice(choiceId);
        }

        [ContextMenu("05 - Cancel")]
        public void Cancel()
        {
            if (Application.isPlaying && events != null)
                events.RequestCancel();
        }
    }
}