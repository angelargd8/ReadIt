using System.Collections;
using Game.Presentation.Effects;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class ClockSceneAnimation : MonoBehaviour
{
    [SerializeField] private ClockMinuteHand minuteHand;
    [SerializeField] private Image victor;
    [SerializeField] private Sprite finalVictorSprite;
    [SerializeField, Min(0.01f)] private float slideSeconds = 0.8f;
    [SerializeField, Min(0.01f)] private float exitSeconds = 2f;
    [SerializeField] private AudioSource doorCreak;
    [SerializeField] private ScreenShake finalShake;
    [SerializeField] private RectTransform characterCreature;
    [SerializeField, Min(0.01f)] private float creatureEntrySeconds = 1f;
    [SerializeField] private AppEventChannelsSO appEvents;

    private RectTransform clock;
    private RectTransform screen;
    private Vector2 restPosition;
    private bool leaving;

    private void Awake()
    {
        clock = (RectTransform)transform;
        screen = (RectTransform)clock.parent;
        restPosition = clock.anchoredPosition;
        minuteHand.enabled = false;
    }

    private IEnumerator Start()
    {
        Canvas.ForceUpdateCanvases();
        PositionClock(0f);
        while (SceneManager.GetSceneByName(SceneFlowManager.LoadingScene).IsValid())
            yield return null;

        yield return Slide(slideSeconds);
        minuteHand.enabled = true;
    }

    public void Finish()
    {
        if (leaving) return;
        leaving = true;
        minuteHand.enabled = false;
        if (finalVictorSprite != null) victor.sprite = finalVictorSprite;
        StartCoroutine(PlayFinale());
    }

    private IEnumerator PlayFinale()
    {
        yield return Slide(exitSeconds);
        doorCreak.Play();
        finalShake.PlayShake();
        while (doorCreak.isPlaying || finalShake.IsShaking)
            yield return null;

        yield return EnterCreature();
        appEvents.RequestGameplayDestination("Discussion");
        gameObject.SetActive(false);
    }

    private IEnumerator EnterCreature()
    {
        Vector2 start = characterCreature.anchoredPosition;
        float elapsed = 0f;
        while (elapsed < creatureEntrySeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float x = Mathf.SmoothStep(start.x, 0f, elapsed / creatureEntrySeconds);
            characterCreature.anchoredPosition = new Vector2(x, start.y);
            yield return null;
        }
    }

    private IEnumerator Slide(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            yield return null;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            PositionClock(Mathf.Clamp01(elapsed / duration));
        }
    }

    private void PositionClock(float progress)
    {
        float restY = clock.localPosition.y + restPosition.y - clock.anchoredPosition.y;
        float bottom = restY + clock.rect.yMin * clock.localScale.y;
        float top = restY + clock.rect.yMax * clock.localScale.y;
        float t = Mathf.SmoothStep(0f, 1f, progress);
        float offset = leaving
            ? Mathf.Min(-600f, screen.rect.yMin - top - 16f) * t
            : Mathf.Max(600f, screen.rect.yMax - bottom) * (1f - t);
        clock.anchoredPosition = restPosition + Vector2.up * offset;
    }
}
