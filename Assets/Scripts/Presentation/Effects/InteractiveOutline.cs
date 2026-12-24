using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

[System.Serializable]
public sealed class InteractiveOutline
{
    [SerializeField, Range(0.5f, 8f)] private float widthPixels = 3f;
    [SerializeField, Min(0.2f)] private float pulseSeconds = 1.4f;

    private Image image;
    private Material original;
    private Material outline;
    private Sprite sprite;
    private float appliedWidth;
    private float appliedPeriod;

    public void Show(Image target)
    {
        if (target == null || target.overrideSprite == null)
        {
            Hide();
            return;
        }
        if (outline == null)
        {
            image = target;
            outline = new Material(Resources.Load<Shader>("InteractiveSilhouette"));
        }

        if (sprite != image.overrideSprite)
        {
            sprite = image.overrideSprite;
            outline.SetVector("_SpriteBounds", DataUtility.GetOuterUV(sprite));
        }
        if (appliedWidth != widthPixels || appliedPeriod != pulseSeconds)
        {
            outline.SetFloat("_WidthPixels", widthPixels);
            outline.SetFloat("_PulseSeconds", pulseSeconds);
            appliedWidth = widthPixels;
            appliedPeriod = pulseSeconds;
        }
        if (image.material == outline) return;
        original = image.material;
        image.material = outline;
    }

    public void Hide()
    {
        if (image != null && image.material == outline)
            image.material = original;
    }

    public void Dispose()
    {
        Hide();
        if (outline != null) Object.Destroy(outline);
    }
}
