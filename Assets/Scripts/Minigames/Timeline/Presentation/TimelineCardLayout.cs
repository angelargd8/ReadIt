using UnityEngine;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class TimelineCardLayout : MonoBehaviour
    {
        public enum LayoutMode
        {
            Drawer,
            Slot,
            Drag
        }

        [Header("Layout References")]

        [SerializeField]
        private RectTransform cardRect;


        [Header("Card Dimensions")]

        [SerializeField]
        private Vector2 drawerSize = new Vector2(120f, 88f);

        [SerializeField]
        private Vector2 slotSize = new Vector2(160f, 112f);

        [SerializeField]
        private Vector2 dragSize = new Vector2(144f, 104f);

        [Min(0f)]
        [SerializeField]
        private float slotPadding = 8f;


        public RectTransform CardRect => cardRect;

        public LayoutMode CurrentMode { get; private set; }
            = LayoutMode.Drawer;

        public Vector2 DrawerSize => drawerSize;

        public Vector2 SlotSize => slotSize;

        public Vector2 DragSize => dragSize;

        public float SlotPadding => slotPadding;


        public bool HasValidReferences =>
            cardRect != null &&
            cardRect.gameObject == gameObject;


        private void Awake()
        {
            if (!HasValidReferences)
            {
                Debug.LogError(
                    "TimelineCardLayout: Invalid RectTransform reference.",
                    this
                );
            }
        }


        // Coloca la carta dentro del Gabetero.
        public bool ApplyDrawerLayout(RectTransform container)
        {
            if (!CanApplyLayout(container, drawerSize))
                return false;

            SetParentAndLayout(container, drawerSize);

            CurrentMode = LayoutMode.Drawer;

            return true;
        }


        // Coloca y centra la carta dentro de CardHolder.
        public bool ApplySlotLayout(RectTransform holder)
        {
            if (!CanApplyLayout(holder, slotSize))
                return false;

            if (slotPadding < 0f)
                return false;

            Vector2 availableSize = holder.rect.size -
                Vector2.one * slotPadding * 2f;

            if (availableSize.x <= 0f ||
                availableSize.y <= 0f)
            {
                Debug.LogWarning(
                    "TimelineCardLayout: CardHolder has insufficient space.",
                    this
                );

                return false;
            }

            float widthScale = availableSize.x / slotSize.x;
            float heightScale = availableSize.y / slotSize.y;

            float fitScale = Mathf.Min(
                1f,
                Mathf.Min(widthScale, heightScale)
            );

            Vector2 fittedSize = slotSize * fitScale;

            SetParentAndLayout(holder, fittedSize);

            CurrentMode = LayoutMode.Slot;

            return true;
        }


        // Prepara la carta dentro de DragLayer.
        public bool ApplyDragLayout(RectTransform dragLayer)
        {
            if (!CanApplyLayout(dragLayer, dragSize))
                return false;

            SetParentAndLayout(dragLayer, dragSize);

            CurrentMode = LayoutMode.Drag;

            return true;
        }


        // Comprueba las referencias antes de modificar la carta.
        private bool CanApplyLayout(
            RectTransform target,
            Vector2 size)
        {
            if (!HasValidReferences)
            {
                Debug.LogError(
                    "TimelineCardLayout: Invalid card reference.",
                    this
                );

                return false;
            }

            if (target == null ||
                target == cardRect ||
                target.IsChildOf(cardRect))
            {
                Debug.LogWarning(
                    "TimelineCardLayout: Invalid target container.",
                    this
                );

                return false;
            }

            if (size.x <= 0f || size.y <= 0f)
            {
                Debug.LogWarning(
                    "TimelineCardLayout: Invalid card dimensions.",
                    this
                );

                return false;
            }

            return true;
        }


        // Configuración común para los tres contenedores.
        private void SetParentAndLayout(
            RectTransform target,
            Vector2 size)
        {
            cardRect.SetParent(target, false);

            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);

            cardRect.localRotation = Quaternion.identity;
            cardRect.localScale = Vector3.one;

            cardRect.sizeDelta = size;
            cardRect.anchoredPosition3D = Vector3.zero;
        }
    }
}