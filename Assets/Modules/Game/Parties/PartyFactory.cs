using System;
using System.Collections.Generic;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Characters;
using DungeonMaster.Game.Rules;

namespace DungeonMaster.Game.Parties
{
    public sealed class PartyFactory
    {
        public const int MinSize = 1;
        public const int MaxSize = 4;

        private readonly CharacterFactory characters;
        private readonly IRandom random;
        private readonly IReadOnlyList<int> sizeWeights;
        private readonly bool sizeGrowsWithRound;

        public PartyFactory(CharacterFactory characters, IRandom random, BalanceSettings settings = null)
        {
            settings ??= new BalanceSettings();
            sizeWeights = settings.PartySizeWeights;
            sizeGrowsWithRound = settings.PartySizeGrowsWithRound;
            this.characters = characters ?? throw new ArgumentNullException(nameof(characters));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>Отряд для раунда: размер min(раунд, 4) или случайный по весам — см. <see cref="BalanceSettings.PartySizeGrowsWithRound"/>.</summary>
        public Party CreatePartyForRound(int round, int level)
        {
            if (round < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(round));
            }

            return sizeGrowsWithRound
                ? Create(Math.Min(round, MaxSize), level)
                : CreateRandomParty(level);
        }

        /// <summary>Отряд случайного размера по весам <see cref="BalanceSettings.PartySizeWeights"/>.</summary>
        public Party CreateRandomParty(int level)
        {
            return Create(MinSize + random.PickWeightedIndex(sizeWeights), level);
        }

        private Party Create(int size, int level)
        {
            var heroes = new List<Hero>(size);
            for (var i = 0; i < size; i++)
            {
                heroes.Add(characters.CreateRandomHero(level));
            }

            return new Party(heroes);
        }
    }
}
