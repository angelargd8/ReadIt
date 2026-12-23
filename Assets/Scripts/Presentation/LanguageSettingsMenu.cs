using UnityEngine;
using UnityEngine.UI;

public static class GameLanguage
{
    private const string Key = "ReadIt.Language";
    public static event System.Action Changed;
    public static bool IsEnglish => PlayerPrefs.GetString(Key, "es") == "en";

    public static string Choose(string spanish, string english) =>
        IsEnglish || string.IsNullOrEmpty(spanish) ? english : spanish;

    public static void SetEnglish(bool english)
    {
        if (english == IsEnglish) return;
        PlayerPrefs.SetString(Key, english ? "en" : "es");
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}

public sealed class LanguageSettingsMenu : MonoBehaviour
{
    [SerializeField] private Button spanishButton;
    [SerializeField] private Button englishButton;

    private void OnEnable()
    {
        spanishButton.onClick.AddListener(SelectSpanish);
        englishButton.onClick.AddListener(SelectEnglish);
        Refresh();
    }

    private void OnDisable()
    {
        spanishButton.onClick.RemoveListener(SelectSpanish);
        englishButton.onClick.RemoveListener(SelectEnglish);
    }

    private void SelectSpanish() => Select(false);
    private void SelectEnglish() => Select(true);

    private void Select(bool english)
    {
        GameLanguage.SetEnglish(english);
        Refresh();
    }

    private void Refresh()
    {
        bool english = GameLanguage.IsEnglish;
        spanishButton.interactable = english;
        englishButton.interactable = !english;
    }
}
