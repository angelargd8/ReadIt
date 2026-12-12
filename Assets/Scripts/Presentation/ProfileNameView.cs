using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class ProfileNameView : MonoBehaviour
{
    private void OnEnable()
    {
        var session = FindFirstObjectByType<SessionService>();
        if (session == null || string.IsNullOrWhiteSpace(session.DisplayName))
            return;

        var label = GetComponent<TextMeshProUGUI>();
        label.richText = false;
        label.text = session.DisplayName;
    }
}
