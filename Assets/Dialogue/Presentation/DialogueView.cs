using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Systems.Dialogue.Data;
using Game.Systems.Dialogue.Events;

namespace Game.Systems.Dialogue.Presentation
{
    [ExecuteAlways]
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

        [SerializeField]
        private bool accumulatePassages = true;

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

        [SerializeField]
        private DialoguePanelLayout responsiveLayout;

        private Vector2 defaultTextOffsetMin;
        private Vector2 defaultTextOffsetMax;

        [Header("Labels")]
        [SerializeField]
        private string nextLabel = "Siguiente";

        [SerializeField]
        private string finishLabel = "Finalizar";

        private DialogueData currentDialogue;

        private DialogueNode currentNode;
        private readonly List<string> fragments = new List<string>();
        private readonly List<int> pageStarts = new List<int>();
        private int fragmentIndex;
        private bool canReturnToPreviousNode;
        private bool IsLastFragment => fragmentIndex == fragments.Count - 1;

        private int totalPages;
        private readonly List<string> passages = new List<string>();

        #region Unity Lifecycle

        private bool gameplayListenersActive;
#if UNITY_EDITOR
        private bool previewDirty;
        private string lastPreviewText;
        private float lastPreviewFontSize;

        private void OnValidate() => previewDirty = true;

        private void OnTransformParentChanged() => previewDirty = true;
#endif

        private void OnEnable()
        {
            if (!Application.IsPlaying(gameObject))
            {
#if UNITY_EDITOR
                previewDirty = true;
#endif
                return;
            }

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
            gameplayListenersActive = true;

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
#if UNITY_EDITOR
            responsiveLayout?.EndPreview();
#endif
            if (!gameplayListenersActive)
                return;
            gameplayListenersActive = false;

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
            pageStarts.Clear();
            fragments.Clear();
            currentNode = null;
            passages.Clear();
            currentDialogue = dialogue;
            responsiveLayout?.SetTitle(dialogue.GetDisplayTitle(GameLanguage.IsEnglish));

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

            bool movingBack = currentPage < pageStarts.Count;
            int depth = currentPage - 1;
            if (depth == pageStarts.Count)
            {
                int start = depth == 0 ? 1 : pageStarts[depth - 1] + fragments.Count;
                pageStarts.Add(start);
            }
            else
            {
                pageStarts.RemoveRange(currentPage, pageStarts.Count - currentPage);
            }

            currentNode = node;
            canReturnToPreviousNode = canGoBack;
            fragments.Clear();
            string text = GameLanguage.IsEnglish &&
                          !string.IsNullOrWhiteSpace(node.EnglishDialogueText)
                ? node.EnglishDialogueText
                : node.DialogueText;
            fragments.AddRange(DialogueNode.SplitText(text));
            if (fragments.Count == 0)
                fragments.Add(string.Empty); // A choices-only node can have no prompt.
            fragmentIndex = movingBack ? fragments.Count - 1 : 0;
            RenderFragment();
        }

        private void RenderFragment()
        {
            string passage = fragments[fragmentIndex];
            if (accumulatePassages && fragmentIndex == 0 && !currentNode.IsNarration && currentNode.Speaker != null)
                passage = $"<b>{currentNode.Speaker.DisplayName}</b>\n{passage}";

            int depth = pageStarts.Count - 1;
            int page = pageStarts[depth] + fragmentIndex;
            if (accumulatePassages)
            {
                int keep = page - 1;
                passages.RemoveRange(keep, passages.Count - keep);
                passages.Add(passage);
                dialogueText.text = string.Join("\n\n", passages);
            }
            else
            {
                dialogueText.text = passage;
            }

            responsiveLayout?.SetCurrentPassage(passage, accumulatePassages && page > 1);
            UpdateNavigation(currentNode, page,
                fragmentIndex > 0 || canReturnToPreviousNode);
            UpdatePresentation(currentNode);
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

            if (currentNode == null) return;
            if (!IsLastFragment)
            {
                fragmentIndex++;
                RenderFragment();
                return;
            }

            events.RequestNext();
        }

        private void RequestPrevious()
        {
            if (currentDialogue == null)
                return;

            if (currentNode == null) return;
            if (fragmentIndex > 0)
            {
                fragmentIndex--;
                RenderFragment();
                return;
            }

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
                !IsLastFragment || !node.HasChoices;

            nextButtonLabel.text = GameLanguage.IsEnglish
                ? IsLastFragment && node.IsEndNode ? "X" : ">"
                : IsLastFragment && node.IsEndNode ? finishLabel : nextLabel;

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

            choicesView.Render(
                IsLastFragment ? node : null,
                RequestChoice
            );

            if (responsiveLayout != null && responsiveLayout.IsConfigured)
                responsiveLayout.Refresh((RectTransform)transform, dialogueText, true);
            else
                UpdateTextLayout(node);
        }

        private void LateUpdate()
        {
#if UNITY_EDITOR
            if (!Application.IsPlaying(gameObject))
            {
                if (dialogueText == null || responsiveLayout == null || !responsiveLayout.IsConfigured)
                    return;
                bool changed = previewDirty || lastPreviewText != dialogueText.text ||
                    lastPreviewFontSize != dialogueText.fontSize;
                previewDirty = false;
                lastPreviewText = dialogueText.text;
                lastPreviewFontSize = dialogueText.fontSize;
                responsiveLayout.Refresh((RectTransform)transform, dialogueText, changed, true);
                return;
            }
#endif
            if (currentDialogue != null && responsiveLayout != null && responsiveLayout.IsConfigured)
                responsiveLayout.Refresh((RectTransform)transform, dialogueText, false);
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
            pageStarts.Clear();
            fragments.Clear();
            currentNode = null;
            passages.Clear();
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

                int fragmentCount = 0;
                string text = GameLanguage.IsEnglish &&
                              !string.IsNullOrWhiteSpace(node.EnglishDialogueText)
                    ? node.EnglishDialogueText
                    : node.DialogueText;
                foreach (string fragment in DialogueNode.SplitText(text))
                    fragmentCount++;
                count += Mathf.Max(1, fragmentCount);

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
