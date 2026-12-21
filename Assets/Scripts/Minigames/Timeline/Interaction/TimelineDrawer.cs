using UnityEngine;

namespace Game.Minigames.Timeline
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class TimelineDrawer : MonoBehaviour
    {
        [Header("Component References")]

        [SerializeField]
        private RectTransform cardsContainer;

        public RectTransform CardsContainer => cardsContainer;

        public bool HasValidReferences =>
            cardsContainer != null &&
            cardsContainer.gameObject == gameObject;

        private void Awake()
        {
            if (!HasValidReferences)
            {
                Debug.LogError(
                    "TimelineDrawer: Invalid cards container reference.",
                    this);
            }
        }

        // Comprueba si una carta pertenece al Gabetero.
        public bool ContainsCard(Timeline_Card card)
        {
            return HasValidReferences &&
                   card != null &&
                   card.transform.parent == cardsContainer;
        }

        // Comprueba si el Gabetero puede recibir una carta.
        public bool CanAcceptCard(Timeline_Card card)
        {
            return isActiveAndEnabled &&
                   HasValidReferences &&
                   card != null &&
                   card.isActiveAndEnabled &&
                   card.IsInitialized &&
                   card.HasValidReferences;
        }

        // Devuelve una carta al Gabetero.
        public bool TryReturnCard(
            Timeline_Card card,
            int siblingIndex = -1)
        {
            if (!Application.isPlaying ||
                !CanAcceptCard(card))
            {
                return false;
            }

            // Una carta debe liberarse de su espacio
            // antes de regresar al Gabetero.
            TimelineSlot sourceSlot =
                card.GetComponentInParent<TimelineSlot>();

            if (sourceSlot != null &&
                sourceSlot.CurrentCard == card)
            {
                return false;
            }

            TimelineCardLayout cardLayout =
                card.GetComponent<TimelineCardLayout>();

            if (cardLayout == null ||
                !cardLayout.HasValidReferences)
            {
                return false;
            }

            if (!cardLayout.ApplyDrawerLayout(cardsContainer))
            {
                return false;
            }

            // Un índice negativo coloca la carta al final.
            if (siblingIndex < 0)
            {
                card.transform.SetAsLastSibling();
            }
            else
            {
                int validIndex = Mathf.Clamp(
                    siblingIndex,
                    0,
                    cardsContainer.childCount - 1);

                card.transform.SetSiblingIndex(validIndex);
            }

            return true;
        }
    }
}
