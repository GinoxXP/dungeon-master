using System;
using System.Collections.Generic;

namespace DungeonMaster.Game.Rules
{
    /// <summary>
    /// Настраиваемые параметры баланса — то, что диздок не фиксирует.
    /// Значения по умолчанию — буквальные правила диздока (балансировка выключена).
    /// Подобранный симулятором профиль — <see cref="Tuned"/>, см. docs/BALANCE.md.
    /// </summary>
    public sealed class BalanceSettings
    {
        private int[] partySizeWeights = { 25, 25, 25, 25 };

        /// <summary>
        /// Размер отряда растёт с раундом: 1-й раунд — 1 герой, 2-й — 2, 3-й — 3, с 4-го — 4.
        /// Если выключено, размер выбирается случайно по <see cref="PartySizeWeights"/>.
        /// </summary>
        public bool PartySizeGrowsWithRound { get; set; } = true;

        /// <summary>Веса размеров отряда 1..4 героя (используются при выключенном <see cref="PartySizeGrowsWithRound"/>).</summary>
        public IReadOnlyList<int> PartySizeWeights
        {
            get => partySizeWeights;
            set
            {
                if (value == null || value.Count != 4)
                {
                    throw new ArgumentException("Exactly 4 weights (party sizes 1..4) are required.", nameof(value));
                }

                partySizeWeights = new int[4];
                for (var i = 0; i < 4; i++)
                {
                    partySizeWeights[i] = value[i];
                }
            }
        }

        /// <summary>Во сколько раз умножается число костей урона ловушки (1d4 при ×2 → 2d4).</summary>
        public int TrapDiceMultiplier { get; set; } = 1;

        /// <summary>
        /// Рост урона ловушки с уровнем героя: число костей × (1 + (уровень − 1) / шаг).
        /// 0 — урон не растёт.
        /// </summary>
        public int TrapDiceLevelStep { get; set; }

        /// <summary>Ловушка разряжается после срабатывания и исчезает с карты. По умолчанию ловушки многоразовые.</summary>
        public bool SingleUseTraps { get; set; }

        /// <summary>DC ловушки растёт вместе с бонусом мастерства героя: DC + (бонус − 2).</summary>
        public bool TrapDcScalesWithLevel { get; set; }

        /// <summary>При успешном спасброске герой получает половину урона (как в ДнД), иначе — ноль.</summary>
        public bool HalfDamageOnSave { get; set; }

        /// <summary>Сколько атак босс делает за раунд боя.</summary>
        public int BossAttacksPerRound { get; set; } = 1;

        /// <summary>
        /// Буквальное прочтение диздока без доработок баланса (то же, что значения по умолчанию):
        /// размер отряда растёт с раундом (1, 2, 3, затем 4), урон ловушек как в таблице, ловушки многоразовые, успешный спасбросок — без урона.
        /// </summary>
        public static BalanceSettings DesignDocLiteral()
        {
            return new BalanceSettings();
        }

        /// <summary>
        /// Профиль, подобранный симулятором (выключен): одиночки редки, урон ловушек ×4 и растёт с уровнем,
        /// половина урона при успешном спасброске, ловушки одноразовые.
        /// </summary>
        public static BalanceSettings Tuned()
        {
            return new BalanceSettings
            {
                PartySizeGrowsWithRound = false,
                PartySizeWeights = new[] { 5, 20, 35, 40 },
                TrapDiceMultiplier = 4,
                TrapDiceLevelStep = 2,
                SingleUseTraps = true,
                HalfDamageOnSave = true,
                TrapDcScalesWithLevel = false,
                BossAttacksPerRound = 1,
            };
        }

        public BalanceSettings Clone()
        {
            return (BalanceSettings)MemberwiseClone();
        }

        public override string ToString()
        {
            var party = PartySizeGrowsWithRound ? "byRound" : string.Join(",", partySizeWeights);
            return $"party[{party}] trap×{TrapDiceMultiplier}/step{TrapDiceLevelStep}{(SingleUseTraps ? " once" : "")} " +
                   $"dc{(TrapDcScalesWithLevel ? "+lvl" : "")} half={HalfDamageOnSave} bossAtk={BossAttacksPerRound}";
        }
    }
}
