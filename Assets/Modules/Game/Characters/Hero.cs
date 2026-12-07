using DungeonMaster.Core.Dice;
using DungeonMaster.Core.Stats;

namespace DungeonMaster.Game.Characters
{
    public sealed class Hero : Character
    {
        public Hero(int id, string name, ClassDefinition definition, AbilityScores abilities, Ability attackAbility, int level)
            : base(id, name, definition, abilities, attackAbility, level)
        {
        }

        public override DiceExpression Damage => Definition.HeroDamage;
    }
}
