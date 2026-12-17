using System;
using UnityEngine;

namespace Game.Systems.Dialogue.Data
{
    [Serializable]
    public class DialogueChoice
    {
        [Header("Identification")]
        [SerializeField] private string choiceId;

        [Header("Presentation")]
        [SerializeField, TextArea(1, 3)]
        private string choiceText;

        [Header("Navigation")]
        [SerializeField] private string nextNodeId;

        public string ChoiceId => choiceId;
        public string ChoiceText => choiceText;
        public string NextNodeId => nextNodeId;

        public static DialogueChoice ForNode(string targetId, string label)
        {
            return new DialogueChoice { choiceId = targetId, choiceText = label, nextNodeId = targetId };
        }

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(choiceId)
                && !string.IsNullOrWhiteSpace(choiceText)
                && !string.IsNullOrWhiteSpace(nextNodeId);
        }
    }
}