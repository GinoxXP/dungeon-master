using System;
using System.Collections.Generic;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Characters;

namespace DungeonMaster.Game.Parties
{
    public sealed class PartyFactory
    {
        public const int MinSize = 1;
        public const int MaxSize = 4;

        private readonly CharacterFactory characters;
        private readonly IRandom random;

        public PartyFactory(CharacterFactory characters, IRandom random)
        {
            this.characters = characters ?? throw new ArgumentNullException(nameof(characters));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public Party CreateRandomParty(int level)
        {
            var size = random.Range(MinSize, MaxSize);
            var heroes = new List<Hero>(size);
            for (var i = 0; i < size; i++)
            {
                heroes.Add(characters.CreateRandomHero(level));
            }

            return new Party(heroes);
        }
    }
}
