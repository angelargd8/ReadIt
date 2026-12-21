using System.Collections.Generic;
using UnityEngine;

namespace Game.Minigames.Timeline
{
    [CreateAssetMenu(
        fileName = "NewTimelineCardCollection",
        menuName = "ReadIt/Minigames/Timeline/Card Collection",
        order = 1)]
    public class TimelineCardCollection : ScriptableObject
    {
        [Header("Card Collection")]

        [Tooltip("Cartas de la Timeline.")]
        [SerializeField]
        private List<TimelineCardData> cards =
            new List<TimelineCardData>();

        // Permite consultar las cartas sin modificar
        // directamente la estructura de la colección.
        public IReadOnlyList<TimelineCardData> Cards
            => cards.AsReadOnly();

        // Cantidad de elementos de la colección.
        public int Count => cards.Count;

        // Genera una copia independiente de la lista.
        public List<TimelineCardData> CreateCardListCopy()
        {
            return new List<TimelineCardData>(cards);
        }
    }
}