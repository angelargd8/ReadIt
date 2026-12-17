using UnityEngine;

[CreateAssetMenu(
    fileName = "Dialogue",
    menuName = "ReadIt/Dialogue"
)]
public class DialogueSO : ScriptableObject
{
    [Header("Informacion general")]
    [SerializeField] private string dialogueTitle;

    [Header("Contenido")]
    [SerializeField] private DialoguePage[] pages;

    public string DialogueTitle => dialogueTitle;
    public DialoguePage[] Pages => pages;

    public int PageCount => pages?.Length ?? 0;
    public bool HasPages => PageCount > 0;
}

[System.Serializable]
public class DialoguePage
{
    [SerializeField] private string characterName;

    [SerializeField] private Sprite characterSprite;

    [SerializeField, TextArea(4, 12)]
    private string text;

    public string CharacterName => characterName;
    public Sprite CharacterSprite => characterSprite;
    public string Text => text;
}