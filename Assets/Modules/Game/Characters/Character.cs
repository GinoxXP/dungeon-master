using System;
using DungeonMaster.Core.Dice;
using DungeonMaster.Core.Stats;

namespace DungeonMaster.Game.Characters
{
    public abstract class Character
    {
        private const int AbilityIncrease = 2;
        private const int MaxAbilityScore = 20;

        private static readonly int[] AbilityIncreaseLevels = { 4, 8, 12, 16, 19 };

        protected Character(int id, string name, ClassDefinition definition, AbilityScores abilities, Ability attackAbility, int level)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (abilities == null)
            {
                throw new ArgumentNullException(nameof(abilities));
            }

            if (level < AbilityMath.MinLevel || level > AbilityMath.MaxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Level must be between 1 and 20.");
            }

            Id = id;
            Name = name;
            Definition = definition;
            Abilities = abilities;
            AttackAbility = attackAbility;
            Level = level;
            MaxHp = ComputeMaxHp();
            CurrentHp = MaxHp;
        }

        public int Id { get; }

        public string Name { get; }

        public CharacterClass Class => Definition.Class;

        public ClassDefinition Definition { get; }

        public AbilityScores Abilities { get; }

        public int Level { get; private set; }

        public int MaxHp { get; private set; }

        public int CurrentHp { get; private set; }

        public bool IsAlive => CurrentHp > 0;

        public int ProficiencyBonus => AbilityMath.ProficiencyBonus(Level);

        public int ArmorClass => 10 + Abilities.Modifier(Ability.Dexterity);

        public int Speed => 30;

        /// <summary>Атакующая (и основная) характеристика; у воина-«ловкача» это Ловкость.</summary>
        public Ability AttackAbility { get; }

        public int AttackModifier => Abilities.Modifier(AttackAbility) + ProficiencyBonus;

        public abstract DiceExpression Damage { get; }

        public void TakeDamage(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Damage cannot be negative.");
            }

            CurrentHp = Math.Max(0, CurrentHp - amount);
        }

        public void RestoreFullHp()
        {
            CurrentHp = MaxHp;
        }

        public void LevelUp()
        {
            if (Level >= AbilityMath.MaxLevel)
            {
                return;
            }

            Level++;
            if (Array.IndexOf(AbilityIncreaseLevels, Level) >= 0)
            {
                Abilities[AttackAbility] = Math.Min(MaxAbilityScore, Abilities[AttackAbility] + AbilityIncrease);
            }

            var oldMax = MaxHp;
            MaxHp = ComputeMaxHp();
            if (IsAlive)
            {
                CurrentHp += MaxHp - oldMax;
            }
        }

        private int ComputeMaxHp()
        {
            return HitPoints.Compute(Definition.HitDie, Level, Abilities.Modifier(Ability.Constitution));
        }
    }
}
