using System;
using System.Collections.Generic;
using DungeonMaster.Core.Dice;
using DungeonMaster.Core.Stats;

namespace DungeonMaster.Game.Characters
{
    public static class ClassCatalog
    {
        private static readonly ClassDefinition[] Definitions =
        {
            new ClassDefinition(
                CharacterClass.Barbarian, "Варвар", Die.D(12),
                DiceExpression.Parse("1d12+3"), DiceExpression.Parse("1d12+3"), Ability.Strength),
            new ClassDefinition(
                CharacterClass.Fighter, "Воин", Die.D(10),
                DiceExpression.Parse("1d8+3"), DiceExpression.Parse("1d8+3"), Ability.Strength),
            new ClassDefinition(
                CharacterClass.Wizard, "Волшебник", Die.D(6),
                DiceExpression.Parse("3d4+3"), DiceExpression.Parse("3d4+3"), Ability.Intelligence),
            new ClassDefinition(
                CharacterClass.Rogue, "Плут", Die.D(8),
                DiceExpression.Parse("1d8+3"), DiceExpression.Parse("1d8+3+2d6"), Ability.Dexterity),
        };

        public static IReadOnlyList<ClassDefinition> All => Definitions;

        public static ClassDefinition Get(CharacterClass characterClass)
        {
            foreach (var definition in Definitions)
            {
                if (definition.Class == characterClass)
                {
                    return definition;
                }
            }

            throw new ArgumentOutOfRangeException(nameof(characterClass), characterClass, "Unknown class.");
        }
    }
}
