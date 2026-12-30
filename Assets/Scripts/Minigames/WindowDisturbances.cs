using System.Collections;
using Game.Presentation.Effects;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class WindowDisturbances : MonoBehaviour
{
    [SerializeField] private ScreenShake shake;
    [SerializeField] private Image blackBackground;
    [SerializeField] private AppEventChannelsSO appEvents;

    [Header("Timing (seconds)")]
    [SerializeField, Min(1f)] private float minInterval = 4f;
    [SerializeField, Min(1f)] private float maxInterval = 9f;
    [SerializeField, Range(0.05f, 0.4f)] private float blinkDuration = 0.12f;

    [Header("Final sequence")]
    [SerializeField, Min(0.1f)] private float finalShakeDuration = 2.5f;
    [SerializeField, Min(0f)] private float finalShakeIntensity = 15f;
    [SerializeField, Min(0)] private int finalBlinkCount = 4;
    [SerializeField, Min(0f)] private float finalBlinkGap = 0.05f;
    [SerializeField, Min(0.05f)] private float finalBlackoutDuration = 0.8f;
    [SerializeField, Min(0.05f)] private float finalFadeDuration = 0.7f;

    private bool finaleStarted;
    private Color overlayColor;

    private void OnEnable()
    {
        if (shake == null || blackBackground == null)
        {
            Debug.LogWarning("Assign Shake and Black Background in Window Disturbances.", this);
            return;
        }

        blackBackground.raycastTarget = false;
        overlayColor = blackBackground.color;
        blackBackground.gameObject.SetActive(false);
        if (!finaleStarted) StartCoroutine(PlayDisturbances());
    }

    private IEnumerator PlayDisturbances()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minInterval, Mathf.Max(minInterval, maxInterval)));
            shake.PlayShake();
            yield return Blink();
        }
    }

    public void PlayFinale()
    {
        if (finaleStarted || !isActiveAndEnabled || shake == null || blackBackground == null) return;

        finaleStarted = true;
        StopAllCoroutines();
        shake.StopShake();
        blackBackground.gameObject.SetActive(false);
        StartCoroutine(Finale());
    }

    private IEnumerator Finale()
    {
        float blinkTrain = Mathf.Max(0, finalBlinkCount - 1) * (blinkDuration + finalBlinkGap);
        float shakeDuration = Mathf.Max(finalShakeDuration, blinkTrain);
        shake.PlayShake(shakeDuration, finalShakeIntensity, buildUp: true);
        yield return new WaitForSecondsRealtime(shakeDuration - blinkTrain);
        if (finalBlinkCount > 0)
            yield return FinalBlackout();

        appEvents.RequestGameplayDestination("LaboratoryC3");
    }

    private IEnumerator FinalBlackout()
    {
        for (int i = 1; i < finalBlinkCount; i++)
        {
            yield return Blink();
            yield return new WaitForSecondsRealtime(finalBlinkGap);
        }

        blackBackground.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(finalBlackoutDuration);
        Color color = overlayColor;
        for (float elapsed = 0f; elapsed < finalFadeDuration; elapsed += Time.unscaledDeltaTime)
        {
            color.a = Mathf.SmoothStep(overlayColor.a, 0f, elapsed / finalFadeDuration);
            blackBackground.color = color;
            yield return null;
        }
        blackBackground.gameObject.SetActive(false);
        blackBackground.color = overlayColor;
    }

    private IEnumerator Blink()
    {
        blackBackground.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(blinkDuration);
        blackBackground.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (blackBackground != null)
        {
            blackBackground.gameObject.SetActive(false);
            if (finaleStarted) blackBackground.color = overlayColor;
        }
        if (shake != null)
            shake.StopShake();
    }
}
