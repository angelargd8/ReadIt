using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.Dialogue.Presentation
{
    public class DialogueChoiceButton : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField]
        private Button button;

        [SerializeField]
        private TMP_Text choiceLabel;

        private string choiceId;

        private Action<string> onSelected;

        private void Awake()
        {
            button.onClick.AddListener(HandleClick);
        }

        public void Bind(
            string id,
            string text,
            Action<string> callback)
        {
            choiceId = id;

            choiceLabel.text = text;

            onSelected = callback;

            button.interactable = true;
        }

        private void HandleClick()
        {
            if (string.IsNullOrWhiteSpace(choiceId))
                return;

            onSelected?.Invoke(choiceId);
        }

        public void SetInteractable(bool value)
        {
            button.interactable = value;
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(
                    HandleClick
                );
            }

            onSelected = null;
        }
    }
}