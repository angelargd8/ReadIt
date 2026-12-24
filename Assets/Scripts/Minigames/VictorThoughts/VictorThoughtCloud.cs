using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Minigames.VictorThoughts
{
    [RequireComponent(typeof(RectTransform))]
    public class VictorThoughtCloud : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IHandCursorTarget
    {
        [SerializeField] private TMP_Text label;
        [Header("Movimiento en proporción al lado corto del área")]
        [Tooltip("Fracción del lado corto que puede recorrer por segundo hacia la cara.")]
        [SerializeField, Min(0.01f)] private float approachSpeed = 0.22f;
        [SerializeField, Min(0f)] private float driftAmplitude = 0.035f;
        [SerializeField, Min(0.1f)] private float driftPeriod = 4f;
        [Tooltip("Velocidad mínima al soltar, en lados cortos del área por segundo.")]
        [SerializeField, Min(0.1f)] private float throwSpeed = 1.15f;

        public TMP_Text Label => label;
        public bool CanUseHandCursor => area != null && motion == Motion.Floating;
        public Vector2 HoverDirection { private get; set; }

        private enum Motion { Floating, Held, Thrown }
        private Motion motion;
        private RectTransform rect;
        private RectTransform area;
        private RectTransform face;
        private Action<VictorThoughtCloud> onCleared;
        private float phase;
        private Vector2 velocity;
        private int pointerId;
        private Vector2 grabOffset;
        // Conservar solo el tramo final del gesto, incluida una posible pausa antes de soltar.
        private const float GestureWindow = 0.12f;
        private readonly List<(float time, Vector2 point)> samples = new List<(float, Vector2)>();

        private float ShortSide => Mathf.Max(1f, Mathf.Min(area.rect.width, area.rect.height));

        public void Initialize(RectTransform playArea, RectTransform faceAnchor, string thought,
            int corner, Action<VictorThoughtCloud> cleared)
        {
            rect = (RectTransform)transform;
            area = playArea;
            face = faceAnchor;
            onCleared = cleared;
            label.text = thought;

            float horizontalPadding = 110f; // suma de cada lado
            float verticalPadding = 100f;   // suma de arriba y abajo
            float maxCloudWidth = Mathf.Min(340f, area.rect.width);

            float naturalTextWidth = label.GetPreferredValues(thought).x;
            float textWidth = Mathf.Clamp(
                Mathf.Ceil(naturalTextWidth),
                1f,
                Mathf.Max(1f, maxCloudWidth - horizontalPadding)
            );

            float textHeight = label.GetPreferredValues(thought, textWidth, Mathf.Infinity).y;

            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, textWidth + horizontalPadding);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Ceil(textHeight) + verticalPadding);

            phase = UnityEngine.Random.Range(0f, 2f * Mathf.PI);

            Rect bounds = area.rect;
            Vector2 start = new Vector2(corner % 2 == 0 ? bounds.xMin : bounds.xMax,
                corner < 2 ? bounds.yMax : bounds.yMin);
            rect.localPosition = KeepInside(start);
        }

        private void LateUpdate()
        {
            if (area == null) return;
            Vector2 position = rect.localPosition;
            float dt = Time.unscaledDeltaTime;

            if (motion == Motion.Held)
            {
                RecordPosition(position);
                return;
            }
            if (motion == Motion.Thrown)
            {
                position += velocity * dt;
                rect.localPosition = position;
                Rect cloudBounds = rect.rect;
                cloudBounds.position += position;
                if (!area.rect.Overlaps(cloudBounds))
                {
                    enabled = false;
                    Destroy(gameObject);
                    onCleared(this);
                }
                return;
            }

            phase += dt * 2f * Mathf.PI / driftPeriod;
            Vector2 drift = new Vector2(Mathf.Sin(phase), Mathf.Cos(phase * 0.7f));
            Vector2 target = area.InverseTransformPoint(face.TransformPoint(face.rect.center));
            target += Vector2.Scale(HoverDirection, rect.rect.size) * 0.43f;
            target += drift * (driftAmplitude * ShortSide);
            rect.localPosition = Vector2.SmoothDamp(position, KeepInside(target), ref velocity,
                0.32f, approachSpeed * ShortSide, dt);
        }

        private Vector2 KeepInside(Vector2 point)
        {
            Rect bounds = area.rect;
            Rect cloud = rect.rect;
            return new Vector2(
                cloud.width >= bounds.width ? bounds.center.x - cloud.center.x :
                    Mathf.Clamp(point.x, bounds.xMin - cloud.xMin, bounds.xMax - cloud.xMax),
                cloud.height >= bounds.height ? bounds.center.y - cloud.center.y :
                    Mathf.Clamp(point.y, bounds.yMin - cloud.yMin, bounds.yMax - cloud.yMax));
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (!CanUseHandCursor || data.button != PointerEventData.InputButton.Left ||
                !TryGetPoint(data, out Vector2 point)) return;
            motion = Motion.Held;
            pointerId = data.pointerId;
            grabOffset = (Vector2)rect.localPosition - point;
            rect.SetAsLastSibling();
            velocity = Vector2.zero;
            samples.Clear();
            RecordPosition(rect.localPosition);
        }

        public void OnDrag(PointerEventData data)
        {
            if (motion == Motion.Held && pointerId == data.pointerId && TryGetPoint(data, out Vector2 point))
                rect.localPosition = point + grabOffset;
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (motion != Motion.Held || pointerId != data.pointerId) return;
            if (TryGetPoint(data, out Vector2 point))
                rect.localPosition = point + grabOffset;

            Vector2 end = rect.localPosition;
            RecordPosition(end);
            var start = samples[0];
            float elapsed = Time.unscaledTime - start.time;
            Vector2 release = (end - start.point) / Mathf.Max(0.025f, elapsed);
            if (release.magnitude >= throwSpeed * ShortSide)
            {
                velocity = release;
                motion = Motion.Thrown;
            }
            else
            {
                motion = Motion.Floating;
            }
            samples.Clear();
        }

        private bool TryGetPoint(PointerEventData data, out Vector2 point) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, data.position, data.pressEventCamera, out point);

        private void RecordPosition(Vector2 point)
        {
            float now = Time.unscaledTime;
            float cutoff = now - GestureWindow;
            // Mantener una muestra anterior al límite para incluir el movimiento entre fotogramas.
            while (samples.Count >= 2 && samples[1].time <= cutoff) samples.RemoveAt(0);
            if (samples.Count > 0 && samples[samples.Count - 1].time == now)
                samples[samples.Count - 1] = (now, point);
            else
                samples.Add((now, point));
        }

        private void OnDisable()
        {
            if (motion == Motion.Held) motion = Motion.Floating;
            samples.Clear();
        }
    }
}
