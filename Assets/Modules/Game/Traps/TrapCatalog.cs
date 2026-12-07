using System;
using System.Collections.Generic;
using DungeonMaster.Core.Dice;
using DungeonMaster.Core.Stats;

namespace DungeonMaster.Game.Traps
{
    /// <summary>Каталог ловушек из диздока (данные неизменяемы).</summary>
    public static class TrapCatalog
    {
        private static readonly TrapDefinition[] Definitions =
        {
            Make(TrapType.ArrowPressurePlate, "Нажимная плита со стрелами", "1d4", Ability.Dexterity, 11),
            Make(TrapType.PitTrapdoor, "Поворотный люк в яму", "1d4", Ability.Dexterity, 12),
            Make(TrapType.SwingingPendulum, "Качающийся маятник", "1d6", Ability.Dexterity, 12),
            Make(TrapType.RottenSpikedFloor, "Гнилой пол с шипами", "1d4", Ability.Dexterity, 12),
            Make(TrapType.CeilingNet, "Сеть под потолком", "1d4", Ability.Dexterity, 11),
            Make(TrapType.GasCylinder, "Газовый баллон", "1d4", Ability.Constitution, 12),
            Make(TrapType.FloorRune, "Руна на полу", "1d6", Ability.Dexterity, 12),
            Make(TrapType.FragileSlab, "Хрупкая плита", "1d6", Ability.Dexterity, 12),
        };

        public static IReadOnlyList<TrapDefinition> All => Definitions;

        public static TrapDefinition Get(TrapType type)
        {
            foreach (var definition in Definitions)
            {
                if (definition.Type == type)
                {
                    return definition;
                }
            }

            throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown trap type.");
        }

        private static TrapDefinition Make(TrapType type, string name, string damage, Ability ability, int dc)
        {
            return new TrapDefinition(type, name, DiceExpression.Parse(damage), ability, dc);
        }
    }
}
