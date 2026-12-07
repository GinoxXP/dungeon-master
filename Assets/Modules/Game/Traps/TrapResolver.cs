using System;
using DungeonMaster.Core.Random;
using DungeonMaster.Core.Dice;
using DungeonMaster.Core.Stats;
using DungeonMaster.Game.Rules;

namespace DungeonMaster.Game.Traps
{
    /// <summary>Бросает спасбросок цели против ловушки и считает урон (не применяя его).</summary>
    public sealed class TrapResolver
    {
        private readonly IRandom random;
        private readonly BalanceSettings settings;

        public TrapResolver(IRandom random, BalanceSettings settings = null)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            this.settings = settings ?? new BalanceSettings();
        }

        /// <summary>Спасбросок без учёта уровня цели (уровень 1).</summary>
        public TrapSaveResult RollSave(TrapType trap, AbilityScores target)
        {
            return RollSave(trap, target, 1);
        }

        /// <summary>Спасбросок цели уровня <paramref name="targetLevel"/>; урон и DC масштабируются по <see cref="BalanceSettings"/>.</summary>
        public TrapSaveResult RollSave(TrapType trap, AbilityScores target, int targetLevel)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            var definition = TrapCatalog.Get(trap);
            var dc = EffectiveDc(definition, settings, targetLevel);
            var natural = random.Range(1, 20);
            var total = natural + target.Modifier(definition.SaveAbility);
            var saved = total >= dc;
            var damage = 0;
            if (!saved || settings.HalfDamageOnSave)
            {
                damage = EffectiveDamage(definition, settings, targetLevel).Roll(random);
                if (saved)
                {
                    damage /= 2;
                }
            }

            return new TrapSaveResult(trap, natural, total, dc, saved, damage);
        }

        /// <summary>Урон ловушки против цели уровня <paramref name="targetLevel"/> с учётом баланса.</summary>
        public static DiceExpression EffectiveDamage(TrapDefinition definition, BalanceSettings settings, int targetLevel)
        {
            var levelFactor = settings.TrapDiceLevelStep > 0 ? 1 + (Math.Max(1, targetLevel) - 1) / settings.TrapDiceLevelStep : 1;
            return Scale(definition.Damage, Math.Max(1, settings.TrapDiceMultiplier) * levelFactor);
        }

        /// <summary>DC спасброска против ловушки для цели уровня <paramref name="targetLevel"/> с учётом баланса.</summary>
        public static int EffectiveDc(TrapDefinition definition, BalanceSettings settings, int targetLevel)
        {
            if (!settings.TrapDcScalesWithLevel)
            {
                return definition.SaveDc;
            }

            var level = Math.Max(AbilityMath.MinLevel, Math.Min(AbilityMath.MaxLevel, targetLevel));
            return definition.SaveDc + AbilityMath.ProficiencyBonus(level) - 2;
        }

        private static DiceExpression Scale(DiceExpression damage, int multiplier)
        {
            if (multiplier == 1)
            {
                return damage;
            }

            var dice = new Die[damage.Dice.Count];
            for (var i = 0; i < dice.Length; i++)
            {
                dice[i] = new Die(damage.Dice[i].Count * multiplier, damage.Dice[i].Sides);
            }

            return new DiceExpression(damage.Bonus, dice);
        }
    }
}
