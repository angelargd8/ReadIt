using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[CreateAssetMenu(menuName = "ReadIt/Settings/Game Typography")]
public class GameTypography : ScriptableObject
{
    private const string PreferenceKey = "ReadIt.Typography.Font";
    [SerializeField] private TMP_FontAsset[] fonts;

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

        selected = font;
        PlayerPrefs.SetString(PreferenceKey, font.name);
        PlayerPrefs.Save();
        foreach (var label in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            label.font = selected;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (selected == null)
            return;

        foreach (var root in scene.GetRootGameObjects())
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                label.font = selected;
    }

    private void OnTextChanged(Object changed)
    {

        if (selected != null && changed is TMP_Text label && label.font != selected)
            pending.Add(label);
    }

    private void ApplyPending()
    {
        foreach (var label in pending)
            if (label != null)
                label.font = selected;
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
