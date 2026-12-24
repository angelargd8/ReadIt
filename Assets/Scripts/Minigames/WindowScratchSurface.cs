using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
[DisallowMultipleComponent]
public sealed class WindowScratchSurface : BaseMeshEffect, IPointerDownHandler,
    IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler, ICanvasRaycastFilter
{
    [SerializeField, Min(1f)] private float brushRadius = 42f;
    [SerializeField, Range(0.1f, 1f)] private float revealAt = 0.9f;
    [SerializeField] private UnityEvent onRevealed = new UnityEvent();

    // Even a checkerboard of visible cells fits in a single Unity UI mesh.
    private const int LongestSide = 160;
    private bool[] erased;
    private int columns, rows, erasedCount;
    private int? pointer;
    private Vector2 lastPoint;
    private bool revealed;

    public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

    public void OnPointerDown(PointerEventData data)
    {
        if (revealed || pointer.HasValue || data.button != PointerEventData.InputButton.Left) return;
        if (!TryGetPoint(data, out Vector2 point)) return;

        Rect rect = graphic.GetPixelAdjustedRect();
        if (!rect.Contains(point)) return;
        if (erased == null)
        {
            float cellSize = Mathf.Max(rect.width, rect.height) / LongestSide;
            columns = Mathf.Clamp(Mathf.RoundToInt(rect.width / cellSize), 1, LongestSide);
            rows = Mathf.Clamp(Mathf.RoundToInt(rect.height / cellSize), 1, LongestSide);
            erased = new bool[columns * rows];
        }

        pointer = data.pointerId;
        lastPoint = point;
        Scratch(rect, point, point);
    }

    public void OnDrag(PointerEventData data)
    {
        if (pointer != data.pointerId || !TryGetPoint(data, out Vector2 point)) return;
        Scratch(graphic.GetPixelAdjustedRect(), lastPoint, point);
        lastPoint = point;
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (pointer != data.pointerId) return;
        OnDrag(data);
        pointer = null;
    }

    protected override void OnDisable()
    {
        pointer = null;
        base.OnDisable();
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera) => !isActiveAndEnabled || !revealed;

    private bool TryGetPoint(PointerEventData data, out Vector2 point) =>
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            graphic.rectTransform, data.position, data.pressEventCamera, out point);

    private void Scratch(Rect rect, Vector2 from, Vector2 to)
    {
        if (rect.width <= 0 || rect.height <= 0) return;
        float cellWidth = rect.width / columns;
        float cellHeight = rect.height / rows;
        Vector2 min = Vector2.Min(from, to) - Vector2.one * brushRadius - rect.min;
        Vector2 max = Vector2.Max(from, to) + Vector2.one * brushRadius - rect.min;
        int left = Mathf.Max(0, Mathf.FloorToInt(min.x / cellWidth));
        int right = Mathf.Min(columns - 1, Mathf.FloorToInt(max.x / cellWidth));
        int bottom = Mathf.Max(0, Mathf.FloorToInt(min.y / cellHeight));
        int top = Mathf.Min(rows - 1, Mathf.FloorToInt(max.y / cellHeight));

        Vector2 stroke = to - from;
        float lengthSquared = stroke.sqrMagnitude;
        int before = erasedCount;
        for (int y = bottom; y <= top; y++)
        {
            for (int x = left; x <= right; x++)
            {
                int index = y * columns + x;
                if (erased[index]) continue;
                Vector2 offset = rect.min + new Vector2((x + 0.5f) * cellWidth, (y + 0.5f) * cellHeight) - from;
                float t = lengthSquared > 0 ? Mathf.Clamp01(Vector2.Dot(offset, stroke) / lengthSquared) : 0;
                if ((offset - t * stroke).sqrMagnitude > brushRadius * brushRadius) continue;
                erased[index] = true;
                erasedCount++;
            }
        }

        if (before == erasedCount) return;
        graphic.SetVerticesDirty();
        if (erasedCount < erased.Length * revealAt) return;
        revealed = true;
        pointer = null;
        onRevealed.Invoke();
    }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || erasedCount == 0) return;
        if (revealed)
        {
            mesh.Clear();
            return;
        }

        // A Simple UI Image uses a single quad. Retain its original UVs for the fog material.
        if (mesh.currentVertCount != 4) return;
        UIVertex lower = default, upper = default;
        mesh.PopulateUIVertex(ref lower, 0);
        mesh.PopulateUIVertex(ref upper, 2);
        mesh.Clear();

        for (int y = 0; y < rows; y++)
        {
            int x = 0;
            while (x < columns)
            {
                while (x < columns && erased[y * columns + x]) x++;
                int start = x;
                while (x < columns && !erased[y * columns + x]) x++;
                if (x == start) continue;
                float left = (float)start / columns, right = (float)x / columns;
                float bottom = (float)y / rows, top = (float)(y + 1) / rows;
                int first = mesh.currentVertCount;
                AddVertex(mesh, lower, upper, left, bottom);
                AddVertex(mesh, lower, upper, left, top);
                AddVertex(mesh, lower, upper, right, top);
                AddVertex(mesh, lower, upper, right, bottom);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first + 2, first + 3, first);
            }
        }
    }

    private static void AddVertex(VertexHelper mesh, UIVertex lower, UIVertex upper, float x, float y)
    {
        lower.position.x = Mathf.Lerp(lower.position.x, upper.position.x, x);
        lower.position.y = Mathf.Lerp(lower.position.y, upper.position.y, y);
        lower.uv0.x = Mathf.Lerp(lower.uv0.x, upper.uv0.x, x);
        lower.uv0.y = Mathf.Lerp(lower.uv0.y, upper.uv0.y, y);
        mesh.AddVert(lower);
    }
}
