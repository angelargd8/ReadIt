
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

        public string Title => title;

        public string Description => description;

        public int HistoricalYear => historicalYear;

        public int ChronologicalOrder => chronologicalOrder;
    }
}
