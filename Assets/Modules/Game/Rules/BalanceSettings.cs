using System;
using System.Collections.Generic;

namespace DungeonMaster.Game.Rules
{
    /// <summary>
    /// Настраиваемые параметры баланса — то, что диздок не фиксирует.
    /// Значения по умолчанию подобраны симулятором (Tests/DungeonMaster.Balance), см. docs/BALANCE.md.
    /// </summary>
    public sealed class BalanceSettings
    {
        private int[] partySizeWeights = { 5, 20, 35, 40 };

        /// <summary>Веса размеров отряда 1..4 героя.</summary>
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
        public int TrapDiceMultiplier { get; set; } = 4;

        /// <summary>
        /// Рост урона ловушки с уровнем героя: число костей × (1 + (уровень − 1) / шаг).
        /// 0 — урон не растёт.
        /// </summary>
        public int TrapDiceLevelStep { get; set; } = 2;

        /// <summary>Ловушка разряжается после срабатывания и исчезает с карты. По умолчанию ловушки многоразовые.</summary>
        public bool SingleUseTraps { get; set; }

        /// <summary>DC ловушки растёт вместе с бонусом мастерства героя: DC + (бонус − 2).</summary>
        public bool TrapDcScalesWithLevel { get; set; }

        /// <summary>При успешном спасброске герой получает половину урона (как в ДнД), иначе — ноль.</summary>
        public bool HalfDamageOnSave { get; set; } = true;

        /// <summary>Сколько атак босс делает за раунд боя.</summary>
        public int BossAttacksPerRound { get; set; } = 1;

        /// <summary>
        /// Буквальное прочтение диздока без доработок баланса: равновероятный размер отряда,
        /// урон ловушек как в таблице, ловушки многоразовые, успешный спасбросок — без урона.
        /// </summary>
        public static BalanceSettings DesignDocLiteral()
        {
            return new BalanceSettings
            {
                PartySizeWeights = new[] { 25, 25, 25, 25 },
                TrapDiceMultiplier = 1,
                TrapDiceLevelStep = 0,
                SingleUseTraps = false,
                HalfDamageOnSave = false,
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
            return $"party[{string.Join(",", partySizeWeights)}] trap×{TrapDiceMultiplier}/step{TrapDiceLevelStep}{(SingleUseTraps ? " once" : "")} " +
                   $"dc{(TrapDcScalesWithLevel ? "+lvl" : "")} half={HalfDamageOnSave} bossAtk={BossAttacksPerRound}";
        }
    }
}
