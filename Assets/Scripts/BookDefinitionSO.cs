using UnityEngine;

[CreateAssetMenu(fileName = "BookDefinitionSO", menuName = "Scriptable Objects/BookDefinitionSO")]
public class BookDefinitionSO : ScriptableObject
{
    public string bookID;
    public string bookName;
    public bool unlokedByDefault = true ;
    public DialogueSO introduction;
    public string destinationScene;

}
