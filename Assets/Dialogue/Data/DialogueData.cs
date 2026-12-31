using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Systems.Dialogue.Data.Validation;

namespace Game.Systems.Dialogue.Data
{
    [CreateAssetMenu(
        fileName = "NewDialogue",
        menuName = "Game/Dialogue/Conversation"
    )]
    public class DialogueData : ScriptableObject
    {
        [Header("Identification")]
        [SerializeField] private string dialogueId;
        [SerializeField] private string dialogueName;
        [SerializeField] private string englishDialogueName;

        [Tooltip("Title printed on the parchment. Defaults to Dialogue Name when empty.")]
        [SerializeField] private string displayTitle;
        [SerializeField] private string englishDisplayTitle;

        [Header("Starting Point")]
        [SerializeField] private string startNodeId;

        [Header("Nodes")]
        [SerializeField]
        private List<DialogueNode> nodes =
            new List<DialogueNode>();

        public string DialogueId => dialogueId;
        public string DialogueName => dialogueName;
        public string DisplayTitle => string.IsNullOrWhiteSpace(displayTitle) ? dialogueName : displayTitle;
        public string GetDisplayTitle(bool english) =>
            !english
                ? DisplayTitle
                : !string.IsNullOrWhiteSpace(englishDisplayTitle)
                    ? englishDisplayTitle
                    : !string.IsNullOrWhiteSpace(englishDialogueName)
                        ? englishDialogueName
                        : DisplayTitle;
        public string StartNodeId => startNodeId;

        public IReadOnlyList<DialogueNode> Nodes =>
            nodes != null
                ? (IReadOnlyList<DialogueNode>)nodes.AsReadOnly()
                : Array.Empty<DialogueNode>();

        public static DialogueData CreateRuntime(string title, List<DialogueNode> pages)
        {
            var dialogue = CreateInstance<DialogueData>();
            dialogue.name = title;
            dialogue.dialogueId = title;
            dialogue.dialogueName = title;
            dialogue.nodes = pages;
            dialogue.startNodeId = pages[0].NodeId;
            return dialogue;
        }

        public DialogueNode GetNode(string nodeId)
        {
            if (string.IsNullOrWhiteSpace(nodeId))
                return null;

            foreach (DialogueNode node in Nodes)
            {
                if (node != null && node.NodeId == nodeId)
                    return node;
            }

            return null;
        }

        public bool ContainsNode(string nodeId)
        {
            return GetNode(nodeId) != null;
        }

        public bool IsValid(out string error)
        {
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(dialogueId))
            {
                error = "Dialogue ID is missing.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(dialogueName))
            {
                error = "Dialogue name is missing.";
                return false;
            }

            if (Nodes.Count == 0)
            {
                error = "Dialogue contains no nodes.";
                return false;
            }

            HashSet<string> nodeIds =
                new HashSet<string>();

            foreach (DialogueNode node in Nodes)
            {
                if (node == null)
                {
                    error = "Null dialogue node.";
                    return false;
                }

                if (!node.IsValid())
                {
                    error = $"Invalid node: {node.NodeId}";
                    return false;
                }

                if (!nodeIds.Add(node.NodeId))
                {
                    error = $"Duplicate node: {node.NodeId}";
                    return false;
                }
            }

            if (!ContainsNode(startNodeId))
            {
                error = "Invalid starting node.";
                return false;
            }
            if (!DialogueValidator.ValidateStructure(this,out error))
            {
                return false;
            }

            foreach (DialogueNode node in Nodes)
            {
                if (node.HasNextNode &&
                    !ContainsNode(node.NextNodeId))
                {
                    error = $"Invalid connection: {node.NodeId}";
                    return false;
                }

                foreach (DialogueChoice choice in node.Choices)
                {
                    if (!ContainsNode(choice.NextNodeId))
                    {
                        error = $"Invalid choice: {choice.ChoiceId}";
                        return false;
                    }
                }
            }

            return true;
        }

        [ContextMenu("Validate Dialogue")]
        private void ValidateDialogue()
        {
            if (!IsValid(out string error))
            {
                Debug.LogError(
                    $"[Dialogue Validation] {error}",
                    this
                );

                return;
            }

            List<string> warnings =
                DialogueValidator.GetWarnings(this);

            foreach (string warning in warnings)
            {
                Debug.LogWarning(
                    $"[Dialogue Validation] {warning}",
                    this
                );
            }

            Debug.Log(
                $"[Dialogue Validation] " +
                $"Dialogue '{dialogueName}' is valid. " +
                $"Warnings: {warnings.Count}",
                this
            );
        }
    }
}
