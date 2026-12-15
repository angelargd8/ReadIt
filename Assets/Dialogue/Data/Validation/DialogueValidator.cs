using System.Collections.Generic;
using Game.Systems.Dialogue.Data;

namespace Game.Systems.Dialogue.Data.Validation
{
    public static class DialogueValidator
    {
        public static bool ValidateStructure(
            DialogueData dialogue,
            out string error)
        {
            error = string.Empty;

            if (dialogue == null)
            {
                error = "Dialogue data is missing.";
                return false;
            }

            foreach (DialogueNode node in dialogue.Nodes)
            {
                if (node == null)
                {
                    error = "Null dialogue node.";
                    return false;
                }

                if (node.HasChoices && node.HasNextNode)
                {
                    error =
                        $"Node '{node.NodeId}' contains " +
                        "choices and a direct next node.";

                    return false;
                }

                HashSet<string> choiceIds =
                    new HashSet<string>();

                foreach (DialogueChoice choice in node.Choices)
                {
                    if (choice == null || !choice.IsValid())
                    {
                        error =
                            $"Invalid choice in node " +
                            $"'{node.NodeId}'.";

                        return false;
                    }

                    if (!choiceIds.Add(choice.ChoiceId))
                    {
                        error =
                            $"Duplicate choice ID " +
                            $"'{choice.ChoiceId}' in node " +
                            $"'{node.NodeId}'.";

                        return false;
                    }
                }
            }

            return true;
        }

        public static List<string> GetWarnings(
            DialogueData dialogue)
        {
            List<string> warnings =
                new List<string>();

            if (dialogue == null ||
                !dialogue.IsValid(out string error))
            {
                return warnings;
            }

            HashSet<string> reachableNodes =
                GetReachableNodes(dialogue);

            HashSet<string> nodesWithExit =
                GetNodesWithExit(dialogue);

            foreach (DialogueNode node in dialogue.Nodes)
            {
                if (!reachableNodes.Contains(node.NodeId))
                {
                    warnings.Add(
                        $"Unreachable node: {node.NodeId}"
                    );

                    continue;
                }

                if (!nodesWithExit.Contains(node.NodeId))
                {
                    warnings.Add(
                        $"Node '{node.NodeId}' has no " +
                        "path to an end node."
                    );
                }
            }

            return warnings;
        }

        private static HashSet<string> GetReachableNodes(
            DialogueData dialogue)
        {
            HashSet<string> visited =
                new HashSet<string>();

            Stack<string> pending =
                new Stack<string>();

            pending.Push(dialogue.StartNodeId);

            while (pending.Count > 0)
            {
                string nodeId = pending.Pop();

                if (!visited.Add(nodeId))
                    continue;

                DialogueNode node =
                    dialogue.GetNode(nodeId);

                if (node == null)
                    continue;

                if (node.HasChoices)
                {
                    foreach (DialogueChoice choice
                             in node.Choices)
                    {
                        pending.Push(choice.NextNodeId);
                    }
                }
                else if (node.HasNextNode)
                {
                    pending.Push(node.NextNodeId);
                }
            }

            return visited;
        }

        private static HashSet<string> GetNodesWithExit(
            DialogueData dialogue)
        {
            HashSet<string> nodesWithExit =
                new HashSet<string>();

            foreach (DialogueNode node in dialogue.Nodes)
            {
                if (node.IsEndNode)
                {
                    nodesWithExit.Add(node.NodeId);
                }
            }

            bool changed;

            do
            {
                changed = false;

                foreach (DialogueNode node in dialogue.Nodes)
                {
                    if (nodesWithExit.Contains(node.NodeId))
                        continue;

                    bool hasExit = false;

                    if (node.HasChoices)
                    {
                        foreach (DialogueChoice choice
                                 in node.Choices)
                        {
                            if (nodesWithExit.Contains(
                                choice.NextNodeId))
                            {
                                hasExit = true;
                                break;
                            }
                        }
                    }
                    else if (node.HasNextNode)
                    {
                        hasExit = nodesWithExit.Contains(
                            node.NextNodeId
                        );
                    }

                    if (hasExit &&
                        nodesWithExit.Add(node.NodeId))
                    {
                        changed = true;
                    }
                }
            }
            while (changed);

            return nodesWithExit;
        }
    }
}