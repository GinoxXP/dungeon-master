using System;

namespace DungeonMaster.Core.Stats
{
    /// <summary>Шесть базовых характеристик персонажа.</summary>
    public sealed class AbilityScores
    {
        public const int AbilityCount = 6;

        private readonly int[] scores = new int[AbilityCount];

        public AbilityScores(int strength, int dexterity, int constitution, int intelligence, int wisdom, int charisma)
        {
            scores[(int)Ability.Strength] = strength;
            scores[(int)Ability.Dexterity] = dexterity;
            scores[(int)Ability.Constitution] = constitution;
            scores[(int)Ability.Intelligence] = intelligence;
            scores[(int)Ability.Wisdom] = wisdom;
            scores[(int)Ability.Charisma] = charisma;
        }

        public int this[Ability ability]
        {
            get => scores[(int)ability];
            set
            {
                if (value < 1)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "Ability score must be at least 1.");
                }

                scores[(int)ability] = value;
            }
        }

        public int Modifier(Ability ability) => AbilityMath.Modifier(this[ability]);

        public AbilityScores Clone()
        {
            return new AbilityScores(
                scores[0], scores[1], scores[2], scores[3], scores[4], scores[5]);
        }

        public override string ToString()
        {
            return $"STR {scores[0]}, DEX {scores[1]}, CON {scores[2]}, INT {scores[3]}, WIS {scores[4]}, CHA {scores[5]}";
        }
    }
}
