using UnityEngine;
using Game.Systems.Dialogue.Data;
using Game.Systems.Dialogue.Events;

namespace Game.Systems.Dialogue.Components
{
    public class DialogueRequestTrigger : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        private DialogueEventChannelsSO events;

        [Header("Dialogue Configuration")]
        [SerializeField]
        private DialogueData dialogue;

        [ContextMenu("Request Dialogue")]
        public void RequestDialogue()
        {
            if (!Application.isPlaying)
                return;

            if (events == null || dialogue == null)
            {
                Debug.LogWarning(
                    "[DialogueTrigger] Missing references.",
                    this
                );

                return;
            }

            events.RequestDialogue(
                dialogue,
                gameObject.scene.handle
            );
        }
    }
}