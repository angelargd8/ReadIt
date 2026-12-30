using System.Collections;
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

        yield return Slide();
        minuteHand.enabled = true;
    }

    public void Finish()
    {
        if (leaving) return;
        leaving = true;
        minuteHand.enabled = false;
        if (finalVictorSprite != null) victor.sprite = finalVictorSprite;
        StartCoroutine(Slide());
    }

    private IEnumerator Slide()
    {
        float elapsed = 0f;
        while (elapsed < slideSeconds)
        {
            yield return null;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            PositionClock(Mathf.Clamp01(elapsed / slideSeconds));
        }
        if (leaving) gameObject.SetActive(false);
    }

    private void PositionClock(float progress)
    {
        float restY = clock.localPosition.y + restPosition.y - clock.anchoredPosition.y;
        float bottom = restY + clock.rect.yMin * clock.localScale.y;
        float top = restY + clock.rect.yMax * clock.localScale.y;
        float t = Mathf.SmoothStep(0f, 1f, progress);
        float offset = leaving
            ? Mathf.Min(-600f, screen.rect.yMin - top) * t
            : Mathf.Max(600f, screen.rect.yMax - bottom) * (1f - t);
        clock.anchoredPosition = restPosition + Vector2.up * offset;
    }
}
