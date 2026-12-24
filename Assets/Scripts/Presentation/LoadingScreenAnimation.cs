using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LoadingScreenAnimation : MonoBehaviour
{
    [SerializeField] private Image character;
    [SerializeField] private Sprite[] frames;
    [SerializeField] private TMP_Text label;
    [SerializeField, Min(0.02f)] private float secondsPerFrame = 0.12f;
    [SerializeField, Min(0.02f)] private float secondsPerDot = 0.2f;

    private double startedAt;

    private void OnEnable()
    {
        startedAt = Time.unscaledTimeAsDouble;
        GameLanguage.Changed += RefreshLabel;
        RefreshLabel();
        Update();
    }

    private void OnDisable() => GameLanguage.Changed -= RefreshLabel;

    private void RefreshLabel()
    {
        label.text = GameLanguage.Choose("Cargando...", "Loading...");
    }

    private void Update()
    {
        double elapsed = Time.unscaledTimeAsDouble - startedAt;
        if (frames != null && frames.Length > 0)
        {
            int index = (int)(elapsed / secondsPerFrame) % frames.Length;
            character.sprite = frames[index];
        }

        int dots = 1 + (int)(elapsed / secondsPerDot) % 3;
        label.maxVisibleCharacters = label.text.Length - 3 + dots;
    }
}
