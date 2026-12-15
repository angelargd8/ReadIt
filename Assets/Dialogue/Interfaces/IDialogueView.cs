
using System.Collections.Generic;
using Game.Systems.Dialogue.Data;

namespace Game.Systems.Dialogue.Interfaces
{
    public interface IDialogueView
    {
        void ShowDialogue(DialogueNode node);

        void ShowChoices(
            IReadOnlyList<DialogueChoice> choices
        );

        void HideDialogue();
    }
}
