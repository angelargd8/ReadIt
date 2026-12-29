using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

[RequireComponent(typeof(RectTransform))]
[DisallowMultipleComponent]
public sealed class ClockMinuteHand : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IInitializePotentialDragHandler, IDragHandler
{
    [SerializeField] private RectTransform hourHand;
    [SerializeField] private UnityEvent onEightPM = new UnityEvent();

    private const float Turns = 1080f; //son 3 vueltas
    private RectTransform minuteHand;
    private RectTransform clock;
    private int? activePointer;
    private float? previousAngle;
    private float degreesTurned;

    private void Awake()
    {
        minuteHand = (RectTransform)transform;
        clock = (RectTransform)minuteHand.parent;
        SetHands();
    }

    public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

    public void OnPointerDown(PointerEventData data)
    {
        if (activePointer.HasValue || degreesTurned >= Turns ||
            data.button != PointerEventData.InputButton.Left) return;

        activePointer = data.pointerId;
        previousAngle = GetPointerAngle(data);
    }

    public void OnDrag(PointerEventData data)
    {
        if (activePointer != data.pointerId) return;

        float? angle = GetPointerAngle(data);
        if (angle.HasValue && previousAngle.HasValue)
        {
            float delta = Mathf.DeltaAngle(previousAngle.Value, angle.Value);
            degreesTurned = Mathf.Clamp(degreesTurned + delta, 0f, Turns);
            SetHands();
        }
        previousAngle = angle;

        if (degreesTurned >= Turns)
        {
            activePointer = null;
            onEightPM.Invoke();
        }
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (activePointer != data.pointerId) return;
        OnDrag(data);
        activePointer = null;
    }

    private void OnDisable() => activePointer = null;

    private float? GetPointerAngle(PointerEventData data)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            clock, data.position, data.pressEventCamera, out Vector2 point)) return null;

        Vector2 offset = point - (Vector2)minuteHand.localPosition;
        // The direction is ambiguous when the pointer passes through the pin.
        if (offset.sqrMagnitude < 64f) return null;
        return Mathf.Atan2(offset.x, offset.y) * Mathf.Rad2Deg;
    }

    private void SetHands()
    {
        minuteHand.localRotation = Quaternion.Euler(0f, 0f, -degreesTurned);
        hourHand.localRotation = Quaternion.Euler(0f, 0f, 207.856f - degreesTurned / 12f);
    }
}
