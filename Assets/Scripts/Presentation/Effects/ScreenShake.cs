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


        public void PlayShake()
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
                ShakeRoutine()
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

        private IEnumerator ShakeRoutine()
        {
            float elapsed = 0f;

            float shakeDuration =
                Mathf.Max(0.01f, duration);

            float shakeIntensity =
                Mathf.Max(0f, intensity);

            while (elapsed < shakeDuration)
            {
                float progress = Mathf.Clamp01(
                    elapsed / shakeDuration
                );

                // Reducir progresivamente
                // la intensidad del movimiento.
                float currentIntensity =
                    shakeIntensity * (1f - progress);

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
