using System;
using System.Collections.Generic;

namespace DungeonMaster.Core.Random
{
    public static class RandomExtensions
    {
        /// <summary>Целое в диапазоне [minInclusive, maxInclusive].</summary>
        public static int Range(this IRandom random, int minInclusive, int maxInclusive)
        {
            return random.Next(minInclusive, maxInclusive + 1);
        }

        /// <summary>true с вероятностью <paramref name="probability"/>.</summary>
        public static bool Chance(this IRandom random, double probability)
        {
            return random.NextDouble() < probability;
        }

        public static T Pick<T>(this IRandom random, IReadOnlyList<T> items)
        {
            if (items == null || items.Count == 0)
            {
                throw new ArgumentException("Cannot pick from an empty list.", nameof(items));
            }

            return items[random.Next(0, items.Count)];
        }

        /// <summary>Индекс по весам (веса неотрицательны, сумма &gt; 0).</summary>
        public static int PickWeightedIndex(this IRandom random, IReadOnlyList<int> weights)
        {
            var total = 0;
            foreach (var weight in weights)
            {
                if (weight < 0)
                {
                    throw new ArgumentException("Weights must be non-negative.", nameof(weights));
                }

                total += weight;
            }

            if (total <= 0)
            {
                throw new ArgumentException("Total weight must be positive.", nameof(weights));
            }

            var roll = random.Next(0, total);
            for (var i = 0; i < weights.Count; i++)
            {
                roll -= weights[i];
                if (roll < 0)
                {
                    return i;
                }
            }

            return weights.Count - 1;
        }
    }
}
