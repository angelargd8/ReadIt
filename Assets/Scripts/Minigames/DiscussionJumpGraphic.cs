using UnityEngine;
using UnityEngine.UI;

public sealed class DiscussionJumpGraphic : MaskableGraphic, ICanvasRaycastFilter
{
    private const int Segments = 80;
    private const float DiscFraction = 0.62f;
    private float phase;

    protected override void OnEnable()
    {
        phase = 0f;
        base.OnEnable();
    }

    private void Update()
    {
        phase = Mathf.Repeat(phase + Time.unscaledDeltaTime / 1.35f, 1f);
        SetVerticesDirty();
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        Rect rect = rectTransform.rect;
        float radius = Mathf.Min(rect.width, rect.height) * 0.5f * DiscFraction;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform, screenPoint, eventCamera, out Vector2 local) &&
            (local - rect.center).sqrMagnitude <= radius * radius;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = rectTransform.rect;
        float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
        float outline = radius * (DiscFraction + 0.06f);
        float approach = Mathf.Lerp(radius, outline, phase);
        DrawBand(mesh, rect.center, 0f, radius * DiscFraction, color);
        DrawBand(mesh, rect.center, outline - 2.5f, outline, Color.white);
        DrawBand(mesh, rect.center, approach - 2f, approach,
            new Color(1f, 1f, 1f, Mathf.Lerp(0.32f, 0.95f, phase)));
    }

    private static void DrawBand(VertexHelper mesh, Vector2 center, float inner, float outer, Color tint)
    {
        int first = mesh.currentVertCount;
        for (int i = 0; i < Segments; i++)
        {
            float angle = i * (2f * Mathf.PI / Segments);
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            mesh.AddVert(center + direction * inner, tint, Vector2.zero);
            mesh.AddVert(center + direction * outer, tint, Vector2.zero);
            int a = first + 2 * i;
            int b = first + 2 * ((i + 1) % Segments);
            mesh.AddTriangle(a, b, a + 1);
            mesh.AddTriangle(a + 1, b, b + 1);
        }
    }
}
