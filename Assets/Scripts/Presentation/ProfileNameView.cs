using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class ProfileNameView : MonoBehaviour
{
    private TextMeshProUGUI label;
    private string fallback;

    private void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
        fallback = label.text;
    }

    private void OnEnable()
    {
        GameLanguage.Changed += Refresh;
        Refresh();
    }

    private void OnDisable() => GameLanguage.Changed -= Refresh;

    private void Refresh()
    {
        var session = FindFirstObjectByType<SessionService>();
        label.richText = false;
        if (session != null && !string.IsNullOrWhiteSpace(session.DisplayName))
            label.text = session.DisplayName;
        else
            label.text = GameLanguage.IsEnglish && MenuLocalization.TryGetEnglish(fallback, out string english)
                ? english : fallback;
    }
}
