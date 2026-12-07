using System;
using System.Collections.Generic;
using DungeonMaster.Core.Random;

namespace DungeonMaster.Game.Tests
{
    /// <summary>
    /// Детерминированный IRandom для тестов. Next возвращает значения из очереди ints
    /// (зажатые в [min, max-1]); если очередь пуста — minInclusive. NextDouble — из очереди doubles, иначе 0.99.
    /// </summary>
    public sealed class ScriptedRandom : IRandom
    {
        private readonly Queue<int> ints;
        private readonly Queue<double> doubles;

        public ScriptedRandom(IEnumerable<int> ints = null, IEnumerable<double> doubles = null)
        {
            this.ints = new Queue<int>(ints ?? Array.Empty<int>());
            this.doubles = new Queue<double>(doubles ?? Array.Empty<double>());
        }

        public int Next(int minInclusive, int maxExclusive)
        {
            if (ints.Count == 0)
            {
                return minInclusive;
            }

            return Math.Max(minInclusive, Math.Min(maxExclusive - 1, ints.Dequeue()));
        }

        public double NextDouble() => doubles.Count == 0 ? 0.99 : doubles.Dequeue();
    }
}
