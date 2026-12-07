using System.Collections.Generic;
using DungeonMaster.Core.Random;

namespace DungeonMaster.Core.Tests
{
    /// <summary>Возвращает заранее заданные значения для Next (смещение от min) и NextDouble.</summary>
    internal sealed class SequenceRandom : IRandom
    {
        private readonly Queue<int> ints;
        private readonly Queue<double> doubles;

        public SequenceRandom(IEnumerable<int> ints, IEnumerable<double> doubles = null)
        {
            this.ints = new Queue<int>(ints);
            this.doubles = new Queue<double>(doubles ?? new double[0]);
        }

        public int Next(int minInclusive, int maxExclusive) => ints.Dequeue();

        public double NextDouble() => doubles.Dequeue();
    }
}
