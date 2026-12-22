using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[CreateAssetMenu(menuName = "ReadIt/Settings/Game Typography")]
public class GameTypography : ScriptableObject
{
    private const string PreferenceKey = "ReadIt.Typography.Font";
    [SerializeField] private TMP_FontAsset[] fonts;
    [SerializeField] private TMP_FontAsset defaultTitleFont;
    [SerializeField] private TMP_FontAsset defaultBodyFont;

    private TMP_FontAsset selected;
    private readonly HashSet<TMP_Text> pending = new HashSet<TMP_Text>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        var settings = Resources.Load<GameTypography>("GameTypography");
        settings.StopListening();
        string savedName = PlayerPrefs.GetString(PreferenceKey);
        settings.selected = System.Array.Find(settings.fonts, font => font != null && font.name == savedName);
        SceneManager.sceneLoaded += settings.OnSceneLoaded;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(settings.OnTextChanged);
        Canvas.preWillRenderCanvases += settings.ApplyPending;
        Application.quitting += settings.StopListening;
    }

    public void SelectFont(TMP_FontAsset font)
    {
        if (font == null || System.Array.IndexOf(fonts, font) < 0)
            return;

        PlayerPrefs.SetString(PreferenceKey, font.name);
        ApplySelection(font);
    }

    public void SelectDefaultFonts()
    {
        PlayerPrefs.DeleteKey(PreferenceKey);
        ApplySelection(null);
    }

    private void ApplySelection(TMP_FontAsset font)
    {
        selected = font;
        PlayerPrefs.Save();
        foreach (var label in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ApplyFont(label);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                ApplyFont(label);
    }

    private TMP_FontAsset FontFor(TMP_Text label)
    {
        if (selected != null) return selected;
        return label.TryGetComponent<TypographyTitle>(out _) ? defaultTitleFont : defaultBodyFont;
    }

    private void ApplyFont(TMP_Text label)
    {
        var font = FontFor(label);
        if (font != null && label.font != font) label.font = font;
    }

    private void OnTextChanged(Object changed)
    {
        if (changed is TMP_Text label && label.font != FontFor(label))
            pending.Add(label);
    }

    private void ApplyPending()
    {
        foreach (var label in pending)
            if (label != null)
                ApplyFont(label);
        pending.Clear();
    }

    private void StopListening()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
        Canvas.preWillRenderCanvases -= ApplyPending;
        Application.quitting -= StopListening;
        pending.Clear();
    }
}
