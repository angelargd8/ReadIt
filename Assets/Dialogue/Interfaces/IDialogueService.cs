
using Game.Systems.Dialogue.Data;

namespace Game.Systems.Dialogue.Interfaces
{
    public interface IDialogueService
    {
        bool IsDialogueActive { get; }

        bool CanGoBack { get; }

        int CurrentPage { get; }

        DialogueData CurrentDialogue { get; }

        DialogueNode CurrentNode { get; }

        bool RequestDialogue(DialogueData dialogue);

        bool Advance();

        bool GoBack();

        bool SelectChoice(string choiceId);

        void CancelDialogue();
    }
}
