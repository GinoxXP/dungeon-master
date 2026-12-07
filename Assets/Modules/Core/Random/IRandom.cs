namespace DungeonMaster.Core.Random
{
    /// <summary>Источник случайности. Вся логика получает случайные числа только через него.</summary>
    public interface IRandom
    {
        /// <summary>Целое в диапазоне [minInclusive, maxExclusive).</summary>
        int Next(int minInclusive, int maxExclusive);

        /// <summary>Число в диапазоне [0, 1).</summary>
        double NextDouble();
    }
}
