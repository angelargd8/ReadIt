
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

        public bool IsValid()
        {
            if (string.IsNullOrWhiteSpace(nodeId))
                return false;

            if (!IsNarration)
            {
                if (speaker == null || !speaker.IsValid())
                    return false;
            }

            if (string.IsNullOrWhiteSpace(dialogueText))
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
