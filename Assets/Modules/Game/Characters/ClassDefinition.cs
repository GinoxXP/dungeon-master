using DungeonMaster.Core.Dice;
using DungeonMaster.Core.Stats;

namespace DungeonMaster.Game.Characters
{
    /// <summary>Неизменяемое описание класса: кость здоровья, урон и основная характеристика атаки.</summary>
    public sealed class ClassDefinition
    {
        public ClassDefinition(
            CharacterClass characterClass,
            string displayName,
            Die hitDie,
            DiceExpression heroDamage,
            DiceExpression bossDamage,
            Ability attackAbility)
        {
            Class = characterClass;
            DisplayName = displayName;
            HitDie = hitDie;
            HeroDamage = heroDamage;
            BossDamage = bossDamage;
            AttackAbility = attackAbility;
        }

        public CharacterClass Class { get; }

        public string DisplayName { get; }

        public Die HitDie { get; }

        public DiceExpression HeroDamage { get; }

        public DiceExpression BossDamage { get; }

        public Ability AttackAbility { get; }
    }
}
