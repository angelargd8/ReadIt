using Game.Systems.Dialogue.Data;

namespace Game.Systems.Dialogue.Core
{
    public class DialogueRunner
    {
        private readonly DialogueState state =
            new DialogueState();

        public DialogueData CurrentDialogue =>
            state.CurrentDialogue;

        public DialogueNode CurrentNode =>
            state.CurrentNode;

        public bool IsActive =>
            state.IsActive;

        public bool CanGoBack =>
            state.CanGoBack;

        public int CurrentPage =>
            state.CurrentPage;

        #region Execution

        public bool Start(DialogueData dialogue)
        {
            if (IsActive || dialogue == null)
                return false;

            return state.Start(dialogue);
        }

        public bool Advance()
        {
            if (!IsActive)
                return false;

            DialogueNode node = CurrentNode;

            if (node == null)
                return false;

            // Wait for the player to select a choice.
            if (node.HasChoices)
                return false;

            // Finish the current conversation.
            if (node.IsEndNode)
            {
                state.Reset();
                return true;
            }

            return state.MoveTo(node.NextNodeId);
        }

        public bool GoBack()
        {
            if (!IsActive || !CanGoBack)
                return false;

            return state.GoBack();
        }

        public bool SelectChoice(string choiceId)
        {
            if (!IsActive ||
                string.IsNullOrWhiteSpace(choiceId))
            {
                return false;
            }

            DialogueNode node = CurrentNode;

            if (node == null || !node.HasChoices)
                return false;

            foreach (DialogueChoice choice in node.Choices)
            {
                if (choice == null ||
                    choice.ChoiceId != choiceId)
                {
                    continue;
                }

                return state.MoveTo(choice.NextNodeId);
            }

            return false;
        }

        public bool Cancel()
        {
            if (!IsActive)
                return false;

            state.Reset();

            return true;
        }

        #endregion
    }
}