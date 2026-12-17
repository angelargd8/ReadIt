using System;
using System.Collections.Generic;
using Game.Systems.Dialogue.Data;
using UnityEngine;
using UnityEngine.UI;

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

        [SerializeField]
        private GameObject choicesPrefab;

        private readonly List<DialogueChoiceButton>
            activeButtons = new List<DialogueChoiceButton>();

        private readonly List<Button>
            fixedChoiceButtons = new List<Button>();

        private GameObject activeChoicesPrefab;

        private Action<string> onChoiceSelected;

        private bool selectionLocked;

        public bool HasValidReferences =>
            choicesContainer != null &&
            choicesContainer != gameObject &&
            choicesContainer.transform.IsChildOf(transform) &&
            (choicesPrefab != null || choiceButtonPrefab != null);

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

            if (choicesPrefab != null)
            {
                RenderFixedChoices(node);
                return;
            }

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

        private void RenderFixedChoices(DialogueNode node)
        {
            activeChoicesPrefab = Instantiate(
                choicesPrefab,
                choicesContainer.transform
            );

            DeactivateFixedChoiceButtons();

            foreach (DialogueChoice choice in node.Choices)
            {
                if (choice == null || !choice.IsValid())
                    continue;

                Button button = FindFixedChoiceButton(choice.ChoiceId);
                if (button == null)
                    continue;

                fixedChoiceButtons.Add(button);
                button.gameObject.SetActive(true);
                button.interactable = true;
                button.onClick.AddListener(
                    () => HandleChoiceSelected(choice.ChoiceId)
                );
            }

            choicesContainer.SetActive(
                fixedChoiceButtons.Count > 0
            );
        }

        private void DeactivateFixedChoiceButtons()
        {
            DeactivateFixedChoiceButton("ButtonObserve");
            DeactivateFixedChoiceButton("ButtonInteract");
        }

        private void DeactivateFixedChoiceButton(string buttonName)
        {
            Transform buttonTransform =
                activeChoicesPrefab.transform.Find(buttonName);

            if (buttonTransform != null)
                buttonTransform.gameObject.SetActive(false);
        }

        private Button FindFixedChoiceButton(string choiceId)
        {
            string buttonName =
                choiceId.Equals("ver", StringComparison.OrdinalIgnoreCase)
                    ? "ButtonObserve"
                    : choiceId.Equals("interactuar", StringComparison.OrdinalIgnoreCase)
                        ? "ButtonInteract"
                        : null;

            if (string.IsNullOrWhiteSpace(buttonName))
                return null;

            Transform buttonTransform =
                activeChoicesPrefab.transform.Find(buttonName);

            return buttonTransform != null
                ? buttonTransform.GetComponent<Button>()
                : null;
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

            foreach (Button button in fixedChoiceButtons)
            {
                if (button != null)
                    button.interactable = false;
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

            for (int i = 0; i < fixedChoiceButtons.Count; i++)
            {
                Button button = fixedChoiceButtons[i];
                if (button == null)
                    continue;

                button.onClick.RemoveAllListeners();
                button.interactable = false;
            }

            fixedChoiceButtons.Clear();

            if (activeChoicesPrefab != null)
            {
                Destroy(activeChoicesPrefab);
                activeChoicesPrefab = null;
            }

            if (choicesContainer != null)
                choicesContainer.SetActive(false);
        }
    }
}