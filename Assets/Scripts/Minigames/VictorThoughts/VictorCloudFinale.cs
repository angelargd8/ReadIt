using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Game.Presentation.Effects;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Minigames.VictorThoughts
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class VictorCloudFinale : MonoBehaviour
    {
        [SerializeField] private ScreenShake backgroundShake;
        [SerializeField] private Sprite cloudSprite;

        [Header("Llegada de las nubes")]
        [SerializeField, Min(0.1f)] private float travelSeconds = 7f;
        [SerializeField, Min(0f)] private float spawnInterval = 0.18f;

        [Header("Cobertura de la pantalla")]
        [SerializeField, Range(1, 10)] private int columns = 5;
        [SerializeField, Range(1, 10)] private int rows = 4;
        [Tooltip("Tamaño de cada nube respecto a su celda. Aumenta el valor para cubrir huecos.")]
        [SerializeField, Range(1f, 4f)] private float overlap = 2.1f;


        [SerializeField] private UnityEngine.Events.UnityEvent onScreenCovered =
        new UnityEngine.Events.UnityEvent();


        private readonly List<RectTransform> clouds = new List<RectTransform>();
        private RectTransform area;
        private bool started;

        [ContextMenu("Probar final en Play")]
        public void PlayFinale()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || started) return;
            if (backgroundShake == null || cloudSprite == null)
            {
                Debug.LogWarning("Asigna Background Shake y Cloud Sprite para reproducir el final.", this);
                return;
            }

            area = (RectTransform)transform;
            started = true;
            StartCoroutine(PlaySequence());
        }

        
        private IEnumerator PlaySequence()
        {
            yield return backgroundShake.PlayAndWait();

            var destinations = new List<Vector2>(columns * rows);
            Coroutine lastArrival = null;
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < columns; column++)
                    destinations.Add(new Vector2((column + 0.5f) / columns, (row + 0.5f) / rows));
                    if (lastArrival != null)
                        yield return lastArrival;

onScreenCovered.Invoke();

            // Cubrir los bordes antes de cerrar el centro.
            Vector2 center = Vector2.one * 0.5f;
            destinations.Sort((a, b) => (b - center).sqrMagnitude.CompareTo((a - center).sqrMagnitude));

            for (int i = 0; i < destinations.Count; i++)
            {
                RectTransform cloud = CreateCloud(destinations[i]);
                lastArrival = StartCoroutine(FloatIn(cloud, destinations[i], i % 4));
                if (spawnInterval > 0f && i + 1 < destinations.Count)
                    yield return new WaitForSecondsRealtime(spawnInterval);
            }
            if (lastArrival != null)
                yield return lastArrival;

            onScreenCovered.Invoke();
            }

        private RectTransform CreateCloud(Vector2 destination)
        {
            var cloud = new GameObject("Nube final", typeof(RectTransform), typeof(Image));
            cloud.layer = gameObject.layer;
            var image = cloud.GetComponent<Image>();
            image.sprite = cloudSprite;
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.SetParent(area, false);
            rect.anchorMin = rect.anchorMax = destination;
            rect.sizeDelta = CloudSize();
            clouds.Add(rect);
            return rect;
        }

        private Vector2 CloudSize()
        {
            float aspect = cloudSprite.rect.width / cloudSprite.rect.height;
            float height = Mathf.Max(area.rect.height / rows, area.rect.width / columns / aspect);
            return new Vector2(height * aspect, height) * overlap;
        }

        private IEnumerator FloatIn(RectTransform cloud, Vector2 destination, int corner)
        {
            var origin = new Vector2(corner % 2, corner / 2);
            Vector2 outward = origin * 2f - Vector2.one;
            for (float elapsed = 0f; elapsed < travelSeconds; elapsed += Time.unscaledDeltaTime)
            {
                float t = elapsed / travelSeconds;
                Vector2 size = area.rect.size;
                Vector2 offset = Vector2.Scale(origin - destination, size)
                    + Vector2.Scale(outward, cloud.sizeDelta) * 0.5f;
                float sway = Mathf.Min(size.x, size.y) * 0.045f * Mathf.Sin(t * Mathf.PI);
                Vector2 drift = new Vector2(Mathf.Sin(2f * Mathf.PI * t + corner),
                    Mathf.Cos(2f * Mathf.PI * t + corner)) * sway;
                cloud.anchoredPosition = offset * (1f - Mathf.SmoothStep(0f, 1f, t)) + drift;
                yield return null;
            }
            cloud.anchoredPosition = Vector2.zero;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (area == null || clouds.Count == 0) return;
            Vector2 size = CloudSize();
            foreach (RectTransform cloud in clouds) cloud.sizeDelta = size;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            foreach (RectTransform cloud in clouds)
                if (cloud != null) Destroy(cloud.gameObject);
            clouds.Clear();
            started = false;
        }
    }
}
