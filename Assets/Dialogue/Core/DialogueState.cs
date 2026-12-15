using System.Collections.Generic;
using Game.Systems.Dialogue.Data;

namespace Game.Systems.Dialogue.Core
{
    public class DialogueState
    {
        private readonly Stack<DialogueNode> history =
            new Stack<DialogueNode>();

        public DialogueData CurrentDialogue
        {
            get;
            private set;
        }

        public DialogueNode CurrentNode
        {
            get;
            private set;
        }

        public bool IsActive =>
            CurrentDialogue != null &&
            CurrentNode != null;

        public bool CanGoBack =>
            IsActive && history.Count > 0;

        public int CurrentPage =>
            IsActive ? history.Count + 1 : 0;

        public bool Start(DialogueData dialogue)
        {
            if (IsActive || dialogue == null)
                return false;

            if (!dialogue.IsValid(out _))
                return false;

            DialogueNode startNode =
                dialogue.GetNode(dialogue.StartNodeId);

            if (startNode == null)
                return false;

            history.Clear();

            CurrentDialogue = dialogue;
            CurrentNode = startNode;

            return true;
        }

        internal bool MoveTo(string nodeId)
        {
            if (!IsActive ||
                string.IsNullOrWhiteSpace(nodeId))
            {
                return false;
            }

            DialogueNode nextNode =
                CurrentDialogue.GetNode(nodeId);

            if (nextNode == null)
                return false;

            history.Push(CurrentNode);

            CurrentNode = nextNode;

            return true;
        }

        internal bool GoBack()
        {
            if (!CanGoBack)
                return false;

            CurrentNode = history.Pop();

            return true;
        }

        internal void Reset()
        {
            history.Clear();

            CurrentDialogue = null;
            CurrentNode = null;
        }
    }
}