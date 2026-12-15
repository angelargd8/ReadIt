using Game.Systems.Dialogue.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.Dialogue.Presentation
{
    public class DialogueCharacterView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField]
        private GameObject characterContainer;

        [SerializeField]
        private TMP_Text characterName;

        [SerializeField]
        private Image characterPortrait;

        [Header("Layout")]
        [SerializeField]
        private float nameOffsetWithPortrait = 200f;

        public void Render(DialogueNode node)
        {
            if (node == null ||
                node.IsNarration ||
                node.Speaker == null)
            {
                Clear();
                return;
            }

            DialogueCharacterData speaker =
                node.Speaker;

            characterName.text =
                speaker.DisplayName;

            bool hasPortrait =
                speaker.Portrait != null;

            characterPortrait.sprite =
                speaker.Portrait;

            characterPortrait.preserveAspect = true;

            characterPortrait.gameObject.SetActive(
                hasPortrait
            );

            RectTransform nameRect =
                characterName.rectTransform;

            Vector2 offset = nameRect.offsetMin;

            offset.x = hasPortrait
                ? nameOffsetWithPortrait
                : 0f;

            nameRect.offsetMin = offset;

            characterContainer.SetActive(true);
        }

        public void Clear()
        {
            characterName.text = string.Empty;

            characterPortrait.sprite = null;

            characterPortrait.gameObject.SetActive(false);

            characterContainer.SetActive(false);
        }
    }
}