using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Systems.Dialogue.Presentation
{
    [Serializable]
    public class DialoguePanelLayout
    {
        public enum ParchmentFormat { Horizontal, Vertical }

        [SerializeField] private ParchmentFormat format;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Image separator;
        [SerializeField] private Image background;
        [SerializeField] private Sprite horizontalPaper;
        [SerializeField] private Sprite verticalPaper;
        [SerializeField] private ScrollRect body;
        [SerializeField] private ScrollRect choices;
        [SerializeField] private RectTransform navigation;
        [SerializeField] private RectTransform portrait;
        [SerializeField] private TMP_Text speaker;

        private Rect lastBounds;
        private Canvas canvas;
        private RectTransform canvasParent;

        private string currentPassage;
        private bool hasHistory;
        private TMP_FontAsset lastFont;
        private float scrollFrom;
        private float scrollTo;
        private float scrollStarted;
        private float lastScrollOffset;
        private bool scrolling;

        public bool IsVertical => format == ParchmentFormat.Vertical;
        public bool IsConfigured => body != null && choices != null && navigation != null &&
            portrait != null && speaker != null && title != null && separator != null && background != null;

        public void SetTitle(string value)
        {
            if (title != null) title.text = value;
            hasHistory = false;
            scrolling = false;
        }

        public void SetCurrentPassage(string passage, bool hasPrevious)
        {
            currentPassage = passage;
            hasHistory = hasPrevious;
        }

#if UNITY_EDITOR
        private DrivenRectTransformTracker previewTracker;
        private bool previewActive;

        private void TrackPreview(RectTransform panel)
        {
            previewTracker.Clear();
            const DrivenTransformProperties rect = DrivenTransformProperties.Anchors |
                DrivenTransformProperties.AnchoredPosition | DrivenTransformProperties.Pivot |
                DrivenTransformProperties.SizeDelta;
            previewTracker.Add(panel, panel, rect | DrivenTransformProperties.Scale);
            previewTracker.Add(panel, title.rectTransform, rect);
            previewTracker.Add(panel, separator.rectTransform, rect);
            previewTracker.Add(panel, navigation, rect);
            previewTracker.Add(panel, (RectTransform)speaker.transform.parent, rect);
            previewTracker.Add(panel, speaker.rectTransform, rect);
            previewTracker.Add(panel, portrait, rect);
            previewTracker.Add(panel, body.viewport, rect);
            previewTracker.Add(panel, body.content, DrivenTransformProperties.SizeDeltaY);
            previewTracker.Add(panel, choices.viewport, rect);
            previewActive = true;
        }

        public void EndPreview()
        {
            if (!previewActive) return;
            previewTracker.Clear();
            if (background != null) background.overrideSprite = null;
            lastBounds = default;
            previewActive = false;
        }
#endif

        public void Refresh(RectTransform panel, TMP_Text text, bool newNode, bool preview = false)
        {
            RectTransform parent = panel.parent as RectTransform;
            if (parent == null && !preview) return;
            if (canvasParent != parent || (canvas == null && parent != null))
            {
                canvasParent = parent;
                canvas = panel.GetComponentInParent<Canvas>()?.rootCanvas;
            }
            // An isolated prefab can be opened without a canvas or parent.
            Rect area = parent != null ? GetAvailableArea(parent) : new Rect(-960f, -540f, 1920f, 1080f);
            Vector2 anchorOrigin = parent != null ? parent.rect.min : Vector2.zero;
            if (area.width <= 0 || area.height <= 0)
                return;

            if (!newNode && area == lastBounds && lastFont == text.font)
            {
                AnimateScroll();
                return;
            }

#if UNITY_EDITOR
            if (preview) TrackPreview(panel);
#endif
            lastBounds = area;
            lastFont = text.font;
            scrolling = false;
            float oldOffset = body.content.anchoredPosition.y;
            float oldPosition = preview ? 1f : body.verticalNormalizedPosition;
            float choicePosition = newNode || !choices.isActiveAndEnabled ? 1f : choices.verticalNormalizedPosition;
            float scale = Mathf.Min(area.width / 560f, area.height / 600f,
                Mathf.Max(1f, Mathf.Min(area.width, area.height) / 1080f));
            float availableWidth = area.width / scale;
            float availableHeight = area.height / scale;
            float outerY = IsVertical ? 0f : Mathf.Min(20f, availableHeight * 0.02f);
            float width = IsVertical
                ? Mathf.Clamp(availableWidth * 0.31f, Mathf.Min(510f, availableWidth), 760f)
                : Mathf.Min(2120f, availableWidth * 0.98f);
            // In portrait, use the available column instead of leaving a narrow strip beside it.
            if (IsVertical && availableWidth < availableHeight)
                width = availableWidth * 0.94f;
            float x = IsVertical ? area.xMax - width * scale * 0.5f : area.center.x;
            float innerX = width * (IsVertical ? 0.115f : 0.085f);
            float innerWidth = width - 2f * innerX;
            float top = IsVertical ? Mathf.Clamp(availableHeight * 0.15f, 72f, 178f) : 60f;

            Sprite paper = IsVertical ? verticalPaper : horizontalPaper;
            if (preview) background.overrideSprite = paper;
            else background.sprite = paper;
            LayoutRebuilder.ForceRebuildLayoutImmediate(navigation);
            float navHeight = Mathf.Max(60f, LayoutUtility.GetPreferredHeight(navigation));
            float bottom = 12f + navHeight + 8f;
            bool hasSpeaker = speaker.transform.parent.gameObject.activeSelf;
            float badgeWidth = Mathf.Min(312f, IsVertical ? innerWidth : innerWidth * 0.40f);
            float badgeHeight = hasSpeaker ? Mathf.Min(64f, badgeWidth * 0.23f) : 0f;
            float titleWidth = Mathf.Min(428f, innerWidth - (!IsVertical && hasSpeaker ? badgeWidth + 10f : 0f));
            float titleHeight = Mathf.Clamp(titleWidth * 0.18f, 46f, 78f);
            float ruleHeight = titleWidth * (29f / 428f);
            float headerHeight = titleHeight + ruleHeight + 12f;
            float textHeight = Mathf.Ceil(text.GetPreferredValues(text.text, innerWidth, Mathf.Infinity).y) + 3f;
            bool hasChoices = choices.content.gameObject.activeSelf;
            float freeHeight = availableHeight - 2f * outerY;
            float height = IsVertical ? freeHeight : Mathf.Min(freeHeight * (hasChoices ? 0.65f : 0.88f),
                Mathf.Max(285f, top + headerHeight + textHeight + bottom));
            panel.anchorMin = panel.anchorMax = Vector2.zero;
            panel.pivot = new Vector2(0.5f, 0f);
            panel.localScale = new Vector3(scale, scale, 1f);
            panel.sizeDelta = new Vector2(width, height);
            panel.anchoredPosition = new Vector2(x - anchorOrigin.x, area.yMin - anchorOrigin.y + outerY * scale);

            SetRect(title.rectTransform, innerX, height - top - titleHeight, titleWidth, titleHeight);
            SetRect(separator.rectTransform, innerX, height - top - titleHeight - ruleHeight, titleWidth, ruleHeight);
            SetRect(navigation, innerX, 12f, innerWidth, navHeight);
            if (hasSpeaker)
            {
                float badgeY = IsVertical ? bottom : height - top - badgeHeight;
                SetRect((RectTransform)speaker.transform.parent, width - innerX - badgeWidth,
                    badgeY, badgeWidth, badgeHeight);
                float icon = portrait.gameObject.activeSelf ? badgeHeight * 0.78f : 0;
                SetRect(portrait, 4, (badgeHeight - icon) / 2f, icon, icon);
                float nameX = Mathf.Max(badgeWidth * 0.17f, icon + 6f);
                SetRect(speaker.rectTransform, nameX, 0, badgeWidth - nameX - 8f, badgeHeight);
                if (IsVertical) bottom += badgeHeight + 8f;
            }

            float bodyTop = height - top - headerHeight;
            if (!preview) choices.gameObject.SetActive(hasChoices);
            if (hasChoices)
            {
                float limit = IsVertical ? (bodyTop - bottom) * 0.42f : freeHeight - height - 10f;
                float choiceWidth = Mathf.Min(850f, innerWidth);
                float choiceY = IsVertical ? bottom : height + 10f;
                SetRect(choices.viewport, width - innerX - choiceWidth, choiceY, choiceWidth, limit);
                LayoutRebuilder.ForceRebuildLayoutImmediate(choices.content);
                float used = Mathf.Min(limit, choices.content.rect.height);
                SetRect(choices.viewport, width - innerX - choiceWidth, choiceY, choiceWidth, used);
                RestoreScroll(choices, choicePosition);
                if (IsVertical) bottom += used + 8f;
            }

            float bodyHeight = Mathf.Max(1f, bodyTop - bottom);
            SetRect(body.viewport, innerX, bottom, innerWidth, bodyHeight);
            float entryHeight = hasHistory
                ? Mathf.Ceil(text.GetPreferredValues(currentPassage, innerWidth, Mathf.Infinity).y) + 3f : textHeight;
            // Leave reading room below a short new passage so earlier entries can move up.
            float tail = hasHistory ? Mathf.Max(0f, bodyHeight * 0.34f - entryHeight) : 0f;
            float contentHeight = Mathf.Max(bodyHeight, textHeight + tail);
            body.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
            float range = contentHeight - bodyHeight;
            if (preview) return;
            if (!newNode || !hasHistory || range < 1f)
            {
                RestoreScroll(body, newNode ? 1f : oldPosition);
                return;
            }

            scrollFrom = Mathf.Clamp(oldOffset, 0f, range);
            scrollTo = Mathf.Clamp(textHeight - entryHeight, 0f, range);
            scrollStarted = Time.realtimeSinceStartup;
            scrolling = Application.isPlaying && Mathf.Abs(scrollTo - scrollFrom) > 1f;
            lastScrollOffset = scrolling ? scrollFrom : scrollTo;
            RestoreScroll(body, 1f - lastScrollOffset / range);
        }

        private void AnimateScroll()
        {
            if (!scrolling) return;
            // A wheel or drag gesture takes over immediately.
            if (Mathf.Abs(body.content.anchoredPosition.y - lastScrollOffset) > 1.5f)
            {
                scrolling = false;
                return;
            }
            float t = Mathf.Clamp01((Time.realtimeSinceStartup - scrollStarted) / 0.24f);
            lastScrollOffset = Mathf.SmoothStep(scrollFrom, scrollTo, t);
            float range = body.content.rect.height - body.viewport.rect.height;
            if (range > 0f) RestoreScroll(body, 1f - lastScrollOffset / range);
            scrolling = t < 1f;
        }

        private Rect GetAvailableArea(RectTransform parent)
        {
            Rect bounds = parent.rect;
            if (canvas == null || canvas.renderMode == RenderMode.WorldSpace || canvas.targetDisplay != 0)
                return bounds;

            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return IntersectSafeArea(parent, camera, UnityEngine.Device.Screen.safeArea);
        }

        private static Rect IntersectSafeArea(RectTransform parent, Camera camera, Rect safe)
        {
            Rect bounds = parent.rect;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.min, camera, out Vector2 min) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.max, camera, out Vector2 max))
                return bounds;

            return Rect.MinMaxRect(Mathf.Max(bounds.xMin, min.x), Mathf.Max(bounds.yMin, min.y),
                Mathf.Min(bounds.xMax, max.x), Mathf.Min(bounds.yMax, max.y));
        }

        private static void SetRect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void RestoreScroll(ScrollRect scroll, float position)
        {
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = Mathf.Clamp01(position);
        }
    }
}
