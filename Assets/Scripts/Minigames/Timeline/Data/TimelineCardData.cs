
using UnityEngine;

namespace Game.Minigames.Timeline
{
    [CreateAssetMenu(
        fileName = "NewTimelineCard",
        menuName = "ReadIt/Minigames/Timeline/Card Data",
        order = 0)]
    public class TimelineCardData : ScriptableObject
    {
        [Header("Identification")]

        [Tooltip("Id de la carta.")]
        [SerializeField]
        private string cardId;

        [Header("Historical Content")]

        [Tooltip("Titulo de la carta.")]
        [SerializeField]
        private string title;

        [Tooltip("Content")]
        [TextArea(3, 8)]
        [SerializeField]
        private string description;

        [SerializeField] private string spanishTitle;
        [SerializeField, TextArea(3, 8)] private string spanishDescription;
        [SerializeField, TextArea(2, 6)] private string spanishHint;
        [SerializeField, TextArea(2, 6)] private string englishHint;
        [SerializeField] private bool isFinalMemory;

        [Tooltip("Año en que ocurrio.")]
        [Min(1)]
        [SerializeField]
        private int historicalYear = 1797;

        [Header("Timeline Configuration")]

        [Tooltip("Orden / posicion correcta.")]
        [Min(1)]
        [SerializeField]
        private int chronologicalOrder = 1;

        // Propiedades públicas de solo lectura.
        public string CardId => cardId;

        public string Title => GameLanguage.Choose(spanishTitle, title);

        public string Description => GameLanguage.Choose(spanishDescription, description);

        public string Hint => GameLanguage.Choose(spanishHint, englishHint);
        public string HintLabel => isFinalMemory
            ? GameLanguage.Choose("Recuerdo final:", "Final memory:")
            : GameLanguage.Choose("Pista para la siguiente carta:", "Hint for the next card:");

        public int HistoricalYear => historicalYear;

        public int ChronologicalOrder => chronologicalOrder;
    }
}
