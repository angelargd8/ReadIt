using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class BookButtonView : MonoBehaviour
{
    [SerializeField] private BookDefinitionSO book;
    [SerializeField] private TMP_Text title;

    private void Reset()
    {
        title = GetComponentInChildren<TMP_Text>(true);
    }

    private void OnEnable()
    {
        Button button = GetComponent<Button>();
        button.interactable = book != null && book.unlokedByDefault;

        if (book == null || title == null)
        {
            Debug.LogWarning("Asigna Book y Title en BookButtonView.", this);
            return;
        }

        title.text = book.bookName;
    }
}
