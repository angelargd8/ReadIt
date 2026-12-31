
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Systems.Dialogue.Data
{
    [Serializable]
    public class DialogueNode
    {
        [Header("Identification")]
        [SerializeField] private string nodeId;

        [SerializeField]
        private DialogueNodeType nodeType =
            DialogueNodeType.Dialogue;

        [Header("Speaker")]
        [SerializeField]
        private DialogueCharacterData speaker;

        [Header("Content")]
        [SerializeField, TextArea(3, 8)]
        private string dialogueText;

        [SerializeField, TextArea(3, 8)]
        private string englishDialogueText;

        [Header("Navigation")]
        [SerializeField] private string nextNodeId;

        [Header("Choices")]
        [SerializeField]
        private List<DialogueChoice> choices =
            new List<DialogueChoice>();

        public string NodeId => nodeId;

        public DialogueNodeType NodeType => nodeType;

        public DialogueCharacterData Speaker => speaker;

        public string DialogueText => dialogueText;

        public string EnglishDialogueText => englishDialogueText;

        public string NextNodeId => nextNodeId;

        public IReadOnlyList<DialogueChoice> Choices =>
            choices != null
                ? (IReadOnlyList<DialogueChoice>)choices.AsReadOnly()
                : Array.Empty<DialogueChoice>();

        public bool IsNarration =>
            nodeType == DialogueNodeType.Narration;

        public bool HasChoices =>
            choices != null && choices.Count > 0;

        public bool HasNextNode =>
            !string.IsNullOrWhiteSpace(nextNodeId);

        public bool IsEndNode =>
            !HasChoices && !HasNextNode;

        public static DialogueNode Narration(string id, string text, List<DialogueChoice> options = null)
        {
            return new DialogueNode
            {
                nodeId = id,
                nodeType = DialogueNodeType.Narration,
                dialogueText = text,
                choices = options ?? new List<DialogueChoice>()
            };
        }

        // Object descriptions are read one sentence at a time in either panel format.
        public static DialogueNode SinglePage(
            string id,
            string text,
            string nextId,
            string englishText = null)
        {
            var node = Narration(id, text);
            node.englishDialogueText = englishText;
            node.nextNodeId = nextId;
            node.ShowOnlyThisPage = true;
            return node;
        }

        public bool ShowOnlyThisPage { get; private set; }

        public static List<DialogueNode> PaginatedNarration(string text)
        {
            var pages = new List<DialogueNode>();
            foreach (string sentence in SplitText(text))
            {
                var page = Narration($"texto_{pages.Count + 1}", sentence);
                page.ShowOnlyThisPage = true;
                if (pages.Count > 0)
                    pages[pages.Count - 1].nextNodeId = page.NodeId;
                pages.Add(page);
            }
            return pages;
        }

        public static IEnumerable<string> SplitText(string text)
        {
            if (string.IsNullOrEmpty(text)) yield break;
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                bool last = i == text.Length - 1;
                if (!last && text[i] != '.' && text[i] != '\r' && text[i] != '\n') continue;
                if (!last && text[i] == '.' && i > 0 && char.IsDigit(text[i - 1]) && char.IsDigit(text[i + 1]))
                    continue;

                if (text[i] == '.')
                {
                    while (i + 1 < text.Length && text[i + 1] == '.') i++;
                    while (i + 1 < text.Length && "»”’\"')]".IndexOf(text[i + 1]) >= 0) i++;
                }

                string sentence = text.Substring(start, i - start + 1).Trim();
                start = i + 1;
                if (sentence.Length == 0) continue;
                yield return sentence;
            }
        }

        public bool IsValid()
        {
            if (string.IsNullOrWhiteSpace(nodeId))
                return false;

            if (!IsNarration)
            {
                if (speaker == null || !speaker.IsValid())
                    return false;
            }

            if (!HasChoices && string.IsNullOrWhiteSpace(dialogueText))
                return false;

            if (HasChoices && HasNextNode)
                return false;

            HashSet<string> choiceIds =
                new HashSet<string>();

            foreach (DialogueChoice choice in Choices)
            {
                if (choice == null || !choice.IsValid())
                    return false;

                if (!choiceIds.Add(choice.ChoiceId))
                    return false;
            }

            return true;
        }
    }
}
