using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Game.Minigames.VictorThoughts
{
    [RequireComponent(typeof(RectTransform))]
    public class VictorThoughtsGame : MonoBehaviour
    {
        [SerializeField] private RectTransform faceAnchor;
        [SerializeField] private VictorThoughtCloud cloudPrefab;

        [Header("Ritmo de aparición")]
        [SerializeField, Min(0f)] private float firstDelay = 1f;
        [SerializeField, Min(0.1f)] private float initialInterval = 2.5f;
        [SerializeField, Min(0.1f)] private float finalInterval = 0.65f;
        [SerializeField, Min(1)] private int clearsPerExtraCloud = 3;
        [SerializeField, Min(1)] private int maxClouds = 3;

        [Header("Pensamientos en orden de aparición")]
        [SerializeField, TextArea(2, 4)] private string[] thoughts =
        {
            "¿Y si se aparta de él por repugnancia al ver la belleza del hombre?",
            "Podría abandonarlo, y él volvería a quedarse solo.",
            "Pero ¿y si tienen hijos?",
            "¿Y si se multiplican?",
            "¿Y si son como él?",
            "Una raza de diablos se propagaría por la tierra y podría poner en peligro a la especie humana.",
            "¿Y si las generaciones futuras pudieran maldecirme como al azote de la humanidad?",
            "Por egoísmo no había vacilado en comprar mi propia paz al precio…",
            "Sus amenazas diabólicas me habían privado del juicio.",
            "¿Tenía yo derecho a imponer, en beneficio propio, semejante maldición a todas las generaciones venideras?"
        };

        [SerializeField] private UnityEvent onCompleted = new UnityEvent();

        private readonly List<VictorThoughtCloud> clouds = new List<VictorThoughtCloud>();
        private RectTransform area;
        private int nextThought;
        private int cleared;
        private int firstCorner;
        private float timeWithRoom;

        private void Start()
        {
            area = (RectTransform)transform;
            if (faceAnchor == null || cloudPrefab == null || cloudPrefab.Label == null ||
                thoughts == null || thoughts.Length == 0 || System.Array.Exists(thoughts, string.IsNullOrWhiteSpace))
            {
                Debug.LogError("Revisa Face Anchor, Cloud Prefab, su Label y la lista de pensamientos.", this);
                enabled = false;
                return;
            }
            firstCorner = Random.Range(0, 4);
        }

        private void Update()
        {
            if (nextThought >= thoughts.Length) return;
            int capacity = Mathf.Min(maxClouds, 1 + cleared / clearsPerExtraCloud);
            if (clouds.Count >= capacity) return;
            // La pregunta final llega cuando Víctor ya ha despejado los demás pensamientos.
            if (nextThought == thoughts.Length - 1 && clouds.Count > 0) return;

            float progress = cleared / (float)Mathf.Max(1, thoughts.Length - 1);
            float interval = nextThought == 0 ? firstDelay : Mathf.Lerp(initialInterval, finalInterval, progress);
            timeWithRoom += Time.unscaledDeltaTime;
            if (timeWithRoom < interval) return;
            timeWithRoom = 0f;

            VictorThoughtCloud cloud = Instantiate(cloudPrefab, area, false);
            int corner = (firstCorner + nextThought) % 4;
            cloud.Initialize(area, faceAnchor, thoughts[nextThought], corner, OnCloudCleared);
            clouds.Add(cloud);
            nextThought++;
            ArrangeClouds();
        }

        private void OnCloudCleared(VictorThoughtCloud cloud)
        {
            clouds.Remove(cloud);
            cleared++;
            ArrangeClouds();
            if (cleared == thoughts.Length) onCompleted.Invoke();
        }

        private void ArrangeClouds()
        {
            for (int i = 0; i < clouds.Count; i++)
            {
                float angle = i * 2f * Mathf.PI / clouds.Count;
                clouds[i].HoverDirection = clouds.Count == 1 ? Vector2.zero :
                    new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
        }
    }
}
