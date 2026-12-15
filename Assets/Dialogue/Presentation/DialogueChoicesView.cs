using System;
using System.Collections.Generic;
using Game.Systems.Dialogue.Data;
using UnityEngine;

namespace Game.Systems.Dialogue.Presentation
{
    [DisallowMultipleComponent]
    public class DialogueChoicesView : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField]
        private GameObject choicesContainer;

        [SerializeField]
        private DialogueChoiceButton choiceButtonPrefab;

        private readonly List<DialogueChoiceButton>
            activeButtons = new List<DialogueChoiceButton>();

        private Action<string> onChoiceSelected;

        private bool selectionLocked;

        public bool HasValidReferences =>
            choicesContainer != null &&
            choicesContainer != gameObject &&
            choicesContainer.transform.IsChildOf(transform) &&
            choiceButtonPrefab != null;

        public void Render(
            DialogueNode node,
            Action<string> callback)
        {
            Clear();

            if (node == null || !node.HasChoices)
                return;

            if (!HasValidReferences || callback == null)
            {
                Debug.LogError(
                    "[DialogueChoicesView] Invalid references.",
                    this
                );

                return;
            }

            onChoiceSelected = callback;

            foreach (DialogueChoice choice in node.Choices)
            {
                if (choice == null || !choice.IsValid())
                    continue;

                DialogueChoiceButton button = Instantiate(
                    choiceButtonPrefab,
                    choicesContainer.transform
                );

                button.Bind(
                    choice.ChoiceId,
                    choice.ChoiceText,
                    HandleChoiceSelected
                );

                activeButtons.Add(button);
            }

            choicesContainer.SetActive(
                activeButtons.Count > 0
            );
        }

        private void HandleChoiceSelected(string choiceId)
        {
            if (selectionLocked ||
                string.IsNullOrWhiteSpace(choiceId) ||
                onChoiceSelected == null)
            {
                return;
            }

            selectionLocked = true;

            foreach (DialogueChoiceButton button in activeButtons)
            {
                if (button != null)
                    button.SetInteractable(false);
            }

            onChoiceSelected.Invoke(choiceId);
        }

        public void Clear()
        {
            onChoiceSelected = null;
            selectionLocked = false;

            foreach (DialogueChoiceButton button in activeButtons)
            {
                if (button == null)
                    continue;

                button.SetInteractable(false);

                button.gameObject.SetActive(false);

                Destroy(button.gameObject);
            }

            activeButtons.Clear();

            if (choicesContainer != null)
                choicesContainer.SetActive(false);
        }
    }
}