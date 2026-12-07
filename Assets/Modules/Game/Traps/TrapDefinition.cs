using DungeonMaster.Core.Dice;
using DungeonMaster.Core.Stats;

namespace DungeonMaster.Game.Traps
{
    /// <summary>Описание ловушки: урон, характеристика спасброска и сложность.</summary>
    public sealed class TrapDefinition
    {
        public TrapDefinition(TrapType type, string displayName, DiceExpression damage, Ability saveAbility, int saveDc)
        {
            Type = type;
            DisplayName = displayName;
            Damage = damage;
            SaveAbility = saveAbility;
            SaveDc = saveDc;
        }

        public TrapType Type { get; }

        public string DisplayName { get; }

        public DiceExpression Damage { get; }

        public Ability SaveAbility { get; }

        public int SaveDc { get; }
    }
}
