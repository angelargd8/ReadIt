using System.Collections;
using UnityEngine;

namespace Game.Presentation.Effects
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class ScreenShake : MonoBehaviour
    {
        [Header("Shake Settings")]
        [SerializeField, Min(0.01f)]
        private float duration = 0.45f;

        [SerializeField, Min(0f)]
        private float intensity = 12f;

        [Header("Movement Axes")]
        [SerializeField]
        private bool horizontal = true;

        [SerializeField]
        private bool vertical = true;

        private RectTransform target;

        private Coroutine shakeRoutine;

        private Vector2 originalPosition;

        public bool IsShaking { get; private set; }

        #region Unity Lifecycle

        private void Awake()
        {
            target = GetComponent<RectTransform>();
        }

        private void OnDisable()
        {
            StopShake();
        }

        #endregion

        #region Public API


        public void PlayShake() => PlayShake(duration, intensity);

        public void PlayContinuous() => PlayShake(float.PositiveInfinity, intensity);

        internal void PlayShake(float seconds, float shakeIntensity, bool buildUp = false)
        {
            if (!isActiveAndEnabled ||
                IsShaking ||
                target == null)
            {
                return;
            }

            originalPosition =
                target.anchoredPosition;

            IsShaking = true;

            shakeRoutine = StartCoroutine(
                ShakeRoutine(Mathf.Max(0.01f, seconds), Mathf.Max(0f, shakeIntensity), buildUp)
            );
        }


        public void StopShake()
        {
            if (!IsShaking)
                return;

            if (shakeRoutine != null)
            {
                StopCoroutine(shakeRoutine);
            }

            RestorePosition();
        }

        public IEnumerator PlayAndWait()
        {
            PlayShake();

            while (IsShaking)
            {
                yield return null;
            }
        }

        #endregion

        #region Shake Execution

        private IEnumerator ShakeRoutine(float shakeDuration, float shakeIntensity, bool buildUp)
        {
            float elapsed = 0f;

            while (elapsed < shakeDuration)
            {
                float progress = Mathf.Clamp01(
                    elapsed / shakeDuration
                );

                float envelope = buildUp ? Mathf.SmoothStep(0.55f, 1f, progress) : 1f - progress;
                float currentIntensity = shakeIntensity * envelope;

                Vector2 offset =
                    Random.insideUnitCircle *
                    currentIntensity;

                if (!horizontal)
                {
                    offset.x = 0f;
                }

                if (!vertical)
                {
                    offset.y = 0f;
                }

                target.anchoredPosition =
                    originalPosition + offset;

                yield return null;

                elapsed += Time.unscaledDeltaTime;
            }

            RestorePosition();
        }

        private void RestorePosition()
        {
            if (target != null)
            {
                target.anchoredPosition =
                    originalPosition;
            }

            shakeRoutine = null;

            IsShaking = false;
        }

        #endregion

        #region Debug

        [ContextMenu("Test Screen Shake")]
        private void TestScreenShake()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning(
                    "[ScreenShake] Enter Play Mode " +
                    "before testing the effect.",
                    this
                );

                return;
            }

            PlayShake();
        }

        #endregion
    }
}
