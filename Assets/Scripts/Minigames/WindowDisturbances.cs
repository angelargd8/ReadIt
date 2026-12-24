using System.Collections;
using Game.Presentation.Effects;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class WindowDisturbances : MonoBehaviour
{
    [SerializeField] private ScreenShake shake;
    [SerializeField] private Image blackBackground;

    [Header("Timing (seconds)")]
    [SerializeField, Min(1f)] private float minInterval = 4f;
    [SerializeField, Min(1f)] private float maxInterval = 9f;
    [SerializeField, Range(0.05f, 0.4f)] private float blinkDuration = 0.12f;

    private void OnEnable()
    {
        if (shake == null || blackBackground == null)
        {
            Debug.LogWarning("Assign Shake and Black Background in Window Disturbances.", this);
            return;
        }

        blackBackground.raycastTarget = false;
        blackBackground.gameObject.SetActive(false);
        StartCoroutine(PlayDisturbances());
    }

    private IEnumerator PlayDisturbances()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minInterval, Mathf.Max(minInterval, maxInterval)));
            shake.PlayShake();
            blackBackground.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(blinkDuration);
            blackBackground.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (blackBackground != null)
            blackBackground.gameObject.SetActive(false);
        if (shake != null)
            shake.StopShake();
    }
}
