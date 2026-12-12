using UnityEngine;

[CreateAssetMenu(fileName = "SupabaseConfigSO", menuName = "Scriptable Objects/SupabaseConfigSO")]
public class SupabaseConfigSO : ScriptableObject
{
    [SerializeField] private string projectUrl;

    [SerializeField] private string publishableKey;

    public string ProjectUrl =>
        projectUrl?.Trim().TrimEnd('/');

    public string PublishableKey =>
        publishableKey?.Trim();
}
