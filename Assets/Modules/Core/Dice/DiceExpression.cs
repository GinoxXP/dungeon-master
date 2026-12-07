using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using DungeonMaster.Core.Random;

namespace DungeonMaster.Core.Dice
{
    /// <summary>Сумма нескольких групп костей и постоянного бонуса, например «1d8+3+2d6».</summary>
    public sealed class DiceExpression
    {
        private readonly Die[] dice;

        public DiceExpression(int bonus, params Die[] dice)
        {
            this.dice = dice == null ? new Die[0] : (Die[])dice.Clone();
            Bonus = bonus;
        }

        public IReadOnlyList<Die> Dice => dice;

        public int Bonus { get; }

        public int Min
        {
            get
            {
                var total = Bonus;
                foreach (var die in dice)
                {
                    total += die.Min;
                }

                return total;
            }
        }

        public int Max
        {
            get
            {
                var total = Bonus;
                foreach (var die in dice)
                {
                    total += die.Max;
                }

                return total;
            }
        }

        public int Roll(IRandom random)
        {
            var total = Bonus;
            foreach (var die in dice)
            {
                total += die.Roll(random);
            }

            return total;
        }

        public DiceExpression WithBonus(int extraBonus) => new DiceExpression(Bonus + extraBonus, dice);

        /// <summary>Разбирает выражение вида «1d12+3», «3d4 + 3», «1d8+3+2d6», «d20-1».</summary>
        public static DiceExpression Parse(string text)
        {
            if (!TryParse(text, out var result))
            {
                throw new FormatException($"Invalid dice expression: '{text}'.");
            }

            return result;
        }

        public static bool TryParse(string text, out DiceExpression result)
        {
            result = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            // Пробелы допустимы только вокруг знаков: «3d4 + 3», но не «1d6 3».
            var trimmed = text.Trim();
            for (var i = 1; i < trimmed.Length - 1; i++)
            {
                if (char.IsWhiteSpace(trimmed[i]) && char.IsLetterOrDigit(trimmed[i - 1]))
                {
                    var next = i + 1;
                    while (next < trimmed.Length && char.IsWhiteSpace(trimmed[next]))
                    {
                        next++;
                    }

                    if (next < trimmed.Length && char.IsLetterOrDigit(trimmed[next]))
                    {
                        return false;
                    }
                }
            }

            var compact = trimmed.Replace(" ", string.Empty).ToLowerInvariant();
            var dice = new List<Die>();
            var bonus = 0;
            var index = 0;
            var first = true;
            while (index < compact.Length)
            {
                var sign = 1;
                if (compact[index] == '+' || compact[index] == '-')
                {
                    sign = compact[index] == '-' ? -1 : 1;
                    index++;
                }
                else if (!first)
                {
                    return false;
                }

                first = false;
                var start = index;
                while (index < compact.Length && compact[index] != '+' && compact[index] != '-')
                {
                    index++;
                }

                var term = compact.Substring(start, index - start);
                if (term.Length == 0)
                {
                    return false;
                }

                var dIndex = term.IndexOf('d');
                if (dIndex < 0)
                {
                    if (!int.TryParse(term, NumberStyles.None, CultureInfo.InvariantCulture, out var flat))
                    {
                        return false;
                    }

                    bonus += sign * flat;
                    continue;
                }

                if (sign < 0)
                {
                    return false;
                }

                var countText = term.Substring(0, dIndex);
                var sidesText = term.Substring(dIndex + 1);
                var count = 1;
                if (countText.Length > 0 && !int.TryParse(countText, NumberStyles.None, CultureInfo.InvariantCulture, out count))
                {
                    return false;
                }

                if (!int.TryParse(sidesText, NumberStyles.None, CultureInfo.InvariantCulture, out var sides) || count <= 0 || sides <= 0)
                {
                    return false;
                }

                dice.Add(new Die(count, sides));
            }

            result = new DiceExpression(bonus, dice.ToArray());
            return true;
        }

        public override string ToString()
        {
            var builder = new StringBuilder();
            foreach (var die in dice)
            {
                if (builder.Length > 0)
                {
                    builder.Append('+');
                }

                builder.Append(die);
            }

            if (Bonus != 0 || builder.Length == 0)
            {
                if (builder.Length > 0 && Bonus > 0)
                {
                    builder.Append('+');
                }

                builder.Append(Bonus.ToString(CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }
    }
}
