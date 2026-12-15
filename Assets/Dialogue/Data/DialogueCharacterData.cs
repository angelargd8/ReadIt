using UnityEngine;

namespace Game.Systems.Dialogue.Data
{
    [CreateAssetMenu(
        fileName = "NewCharacter",
        menuName = "Game/Dialogue/Character"
    )]
    public class DialogueCharacterData : ScriptableObject
    {
        [Header("Identification")]
        [SerializeField] private string characterId;

        [Header("Presentation")]
        [SerializeField] private string displayName;
        [SerializeField] private Sprite portrait;

        public string CharacterId => characterId;
        public string DisplayName => displayName;
        public Sprite Portrait => portrait;

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(characterId)
                && !string.IsNullOrWhiteSpace(displayName);
        }
    }
}