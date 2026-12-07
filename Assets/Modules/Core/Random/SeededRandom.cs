namespace DungeonMaster.Core.Random
{
    public sealed class SeededRandom : IRandom
    {
        private readonly System.Random random;

        public SeededRandom()
        {
            random = new System.Random();
        }

        public SeededRandom(int seed)
        {
            random = new System.Random(seed);
        }

        public int Next(int minInclusive, int maxExclusive) => random.Next(minInclusive, maxExclusive);

        public double NextDouble() => random.NextDouble();
    }
}
