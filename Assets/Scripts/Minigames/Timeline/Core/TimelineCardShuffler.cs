
using System;
using System.Collections.Generic;

namespace Game.Minigames.Timeline
{
    public static class TimelineCardShuffler
    {
        // Genera una copia mezclada utilizando una semilla automática.
        public static List<TimelineCardData> CreateShuffledList(
            TimelineCardCollection collection)
        {
            return CreateShuffledList(collection, new Random());
        }

        // Permite utilizar una semilla específica para pruebas.
        public static List<TimelineCardData> CreateShuffledList(
            TimelineCardCollection collection,
            int seed)
        {
            return CreateShuffledList(collection, new Random(seed));
        }

        // Genera una copia independiente de la colección.
        private static List<TimelineCardData> CreateShuffledList(
            TimelineCardCollection collection,
            Random random)
        {
            if (collection == null)
            {
                throw new ArgumentNullException(nameof(collection));
            }

            List<TimelineCardData> shuffledCards =
                collection.CreateCardListCopy();

            ShuffleInPlace(shuffledCards, random);

            return shuffledCards;
        }

        // Mezcla una lista existente mediante Fisher-Yates.
        public static void ShuffleInPlace<T>(
            IList<T> items,
            Random random)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = random.Next(0, i + 1);

                T temporaryItem = items[i];

                items[i] = items[j];
                items[j] = temporaryItem;
            }
        }
    }
}
