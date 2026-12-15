using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Systems.Dialogue.Data;
using Game.Systems.Dialogue.Events;

namespace Game.Systems.Dialogue.Presentation
{
    public class DialogueView : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        private DialogueEventChannelsSO events;

        [Header("Panel")]
        [SerializeField]
        private GameObject visualRoot;

        [Header("Content")]
        [SerializeField]
        private TMP_Text dialogueText;

        [Header("Navigation")]
        [SerializeField]
        private Button previousButton;

        [SerializeField]
        private Button nextButton;

        [SerializeField]
        private TMP_Text nextButtonLabel;

        [SerializeField]
        private TMP_Text pageIndicator;

        [Header("Character Presentation")]
        [SerializeField]
        private DialogueCharacterView characterView;

        [Header("Choices Presentation")]
        [SerializeField]
        private DialogueChoicesView choicesView;

        [Header("Content Layout")]
        [SerializeField]
        private float portraitTextOffset = 200f;

        [SerializeField]
        private float speakerTextOffset = 60f;

        private Vector2 defaultTextOffsetMin;
        private Vector2 defaultTextOffsetMax;

        [Header("Labels")]
        [SerializeField]
        private string nextLabel = "Siguiente";

        [SerializeField]
        private string finishLabel = "Finalizar";

        private DialogueData currentDialogue;

        private int totalPages;

        #region Unity Lifecycle

        private void Awake()
        {
            if (!ValidateReferences())
            {
                enabled = false;
                return;
            }

            defaultTextOffsetMin =
                dialogueText.rectTransform.offsetMin;

            defaultTextOffsetMax =
                dialogueText.rectTransform.offsetMax;

            HidePanel();
        }

        private void OnEnable()
        {
            if (!ValidateReferences())
                return;

            events.DialogueStarted +=
                HandleDialogueStarted;

            events.DialogueNodeChanged +=
                HandleNodeChanged;

            events.DialogueFinished +=
                HandleDialogueEnded;

            events.DialogueCancelled +=
                HandleDialogueEnded;

            previousButton.onClick.AddListener(
                RequestPrevious
            );

            nextButton.onClick.AddListener(
                RequestNext
            );
        }

        private void OnDisable()
        {
            if (events != null)
            {
                events.DialogueStarted -=
                    HandleDialogueStarted;

                events.DialogueNodeChanged -=
                    HandleNodeChanged;

                events.DialogueFinished -=
                    HandleDialogueEnded;

                events.DialogueCancelled -=
                    HandleDialogueEnded;
            }

            if (previousButton != null)
            {
                previousButton.onClick.RemoveListener(
                    RequestPrevious
                );
            }

            if (nextButton != null)
            {
                nextButton.onClick.RemoveListener(
                    RequestNext
                );
            }

            HidePanel();
        }

        #endregion

        #region Event Handlers

        private void HandleDialogueStarted(
            DialogueData dialogue)
        {
            currentDialogue = dialogue;

            totalPages =
                CalculateLinearPageCount(dialogue);

            ShowPanel();
        }

        private void HandleNodeChanged(
            DialogueNode node,
            int currentPage,
            bool canGoBack)
        {
            if (currentDialogue == null || node == null)
                return;

            dialogueText.text = node.DialogueText;

            UpdateNavigation(
                node,
                currentPage,
                canGoBack
            );

            UpdatePresentation(node);
        }

        private void HandleDialogueEnded(
            DialogueData dialogue)
        {
            if (currentDialogue != dialogue)
                return;

            HidePanel();
        }

        #endregion

        #region Navigation

        private void RequestNext()
        {
            if (currentDialogue == null)
                return;

            events.RequestNext();
        }

        private void RequestPrevious()
        {
            if (currentDialogue == null)
                return;

            events.RequestPrevious();
        }

        private void RequestChoice(string choiceId)
        {
            if (currentDialogue == null ||
                string.IsNullOrWhiteSpace(choiceId))
            {
                return;
            }

            events.RequestChoice(choiceId);
        }

        private void UpdateNavigation(
            DialogueNode node,
            int currentPage,
            bool canGoBack)
        {
            previousButton.interactable =
                canGoBack;

            nextButton.interactable =
                !node.HasChoices;

            nextButtonLabel.text =
                node.IsEndNode
                    ? finishLabel
                    : nextLabel;

            pageIndicator.text =
                totalPages > 0
                    ? $"{currentPage} / {totalPages}"
                    : $"{currentPage}";
        }

        #endregion

        #region Presentation

        private void UpdatePresentation(DialogueNode node)
        {
            characterView.Render(node);

            UpdateTextLayout(node);

            choicesView.Render(
                node,
                RequestChoice
            );
        }
        private void UpdateTextLayout(DialogueNode node)
{
    ResetTextLayout();

    if (node == null ||
        node.IsNarration ||
        node.Speaker == null)
    {
        return;
    }

    RectTransform textRect =
        dialogueText.rectTransform;

    Vector2 offsetMin = defaultTextOffsetMin;
    Vector2 offsetMax = defaultTextOffsetMax;

    bool hasPortrait =
        node.Speaker.Portrait != null;

    if (hasPortrait)
    {
        offsetMin.x += portraitTextOffset;
    }

    offsetMax.y -= speakerTextOffset;

    textRect.offsetMin = offsetMin;
    textRect.offsetMax = offsetMax;
}

        private void ResetTextLayout()
        {
            if (dialogueText == null)
                return;

            dialogueText.rectTransform.offsetMin =
                defaultTextOffsetMin;

            dialogueText.rectTransform.offsetMax =
                defaultTextOffsetMax;
        }

        private void ShowPanel()
        {
            visualRoot.SetActive(true);
        }

        private void HidePanel()
        {
            currentDialogue = null;
            totalPages = 0;

            if (characterView != null)
                characterView.Clear();

            if (choicesView != null)
                choicesView.Clear();

            if (visualRoot != null)
                visualRoot.SetActive(false);

            if (dialogueText != null)
                dialogueText.text = string.Empty;

            if (pageIndicator != null)
                pageIndicator.text = string.Empty;

            if (previousButton != null)
                previousButton.interactable = false;

            if (nextButton != null)
                nextButton.interactable = false;

            if (nextButtonLabel != null)
                nextButtonLabel.text = nextLabel;
        }

        #endregion

        #region Page Calculation

        private int CalculateLinearPageCount(
            DialogueData dialogue)
        {
            if (dialogue == null)
                return 0;

            HashSet<string> visited =
                new HashSet<string>();

            string nodeId = dialogue.StartNodeId;

            int count = 0;

            while (!string.IsNullOrWhiteSpace(nodeId))
            {
                if (!visited.Add(nodeId))
                    return 0;

                DialogueNode node =
                    dialogue.GetNode(nodeId);

                if (node == null || node.HasChoices)
                    return 0;

                count++;

                if (node.IsEndNode)
                    return count;

                nodeId = node.NextNodeId;
            }

            return 0;
        }

        #endregion

        #region Validation

    private bool ValidateReferences()
    {
        bool valid =
            events != null &&
            visualRoot != null &&
            visualRoot != gameObject &&
            visualRoot.transform.IsChildOf(transform) &&
            dialogueText != null &&
            previousButton != null &&
            nextButton != null &&
            nextButtonLabel != null &&
            pageIndicator != null &&
            characterView != null &&
            choicesView != null &&
            choicesView.HasValidReferences;

        if (!valid)
        {
            Debug.LogError(
                "[DialogueView] Missing or invalid references.",
                this
            );
        }

        return valid;
    }

        #endregion
    }
}