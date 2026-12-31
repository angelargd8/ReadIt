using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public sealed class DiscussionFragment : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private DiscussionGame game;
    private RectTransform rect;
    private Vector2 grabOffset;
    private int? pointer;
    public int AnswerIndex { get; private set; }
    public int BankIndex { get; private set; }
    public int Slot { get; private set; } = -1;
    public string Text { get; private set; }

    public void SetUp(DiscussionGame owner, int answerIndex, int bankIndex, string text)
    {
        game = owner;
        rect = (RectTransform)transform;
        AnswerIndex = answerIndex;
        BankIndex = bankIndex;
        Text = text;
        GetComponent<Image>().raycastTarget = true;
        GetComponentInChildren<TMP_Text>().raycastTarget = false;
        Place(-1);
    }

    public void Place(int slot)
    {
        Slot = slot;
        game.PositionPiece(rect, slot < 0 ? BankIndex : slot, slot >= 0);
    }

    public void OnBeginDrag(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || !game.BeginDrag(this)) return;
        pointer = data.pointerId;
        // Draw above both rows during the drag, keeping the bubble's on-screen size.
        Vector2 size = rect.rect.size;
        Vector3 position = rect.position;
        rect.SetParent(game.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.position = position;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rect.parent as RectTransform,
            data.position, data.pressEventCamera, out var point);
        grabOffset = (Vector2)rect.localPosition - point;
        rect.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData data)
    {
        if (pointer != data.pointerId) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect.parent as RectTransform,
            data.position, data.pressEventCamera, out var point))
            rect.localPosition = point + grabOffset;
    }

    public void OnEndDrag(PointerEventData data)
    {
        if (pointer != data.pointerId) return;
        pointer = null;
        game.Drop(this, data.position, data.pressEventCamera);
    }
}
