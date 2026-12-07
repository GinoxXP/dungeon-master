using DungeonMaster.Core.Dice;
using DungeonMaster.Core.Random;
using NUnit.Framework;

namespace DungeonMaster.Core.Tests
{
    public class DiceTests
    {
        [TestCase(4, 3)]
        [TestCase(6, 4)]
        [TestCase(8, 5)]
        [TestCase(10, 6)]
        [TestCase(12, 7)]
        public void AverageRoundedUp(int sides, int expected)
        {
            Assert.That(Die.D(sides).AverageRoundedUp, Is.EqualTo(expected));
        }

        [Test]
        public void Roll_SumsDiceAndBonus()
        {
            // Next возвращает «сырые» значения; Range(1, sides) вызывает Next(1, sides + 1).
            var random = new SequenceRandom(new[] { 5, 2, 6 });
            var expression = new DiceExpression(3, new Die(1, 8), new Die(2, 6));
            Assert.That(expression.Roll(random), Is.EqualTo(5 + 2 + 6 + 3));
        }

        [Test]
        public void Roll_StaysWithinBounds()
        {
            var random = new SeededRandom(42);
            var expression = DiceExpression.Parse("3d4+3");
            for (var i = 0; i < 1000; i++)
            {
                var value = expression.Roll(random);
                Assert.That(value, Is.InRange(expression.Min, expression.Max));
            }

            Assert.That(expression.Min, Is.EqualTo(6));
            Assert.That(expression.Max, Is.EqualTo(15));
        }

        [TestCase("1d12+3", "1d12+3")]
        [TestCase("3d4 + 3", "3d4+3")]
        [TestCase("1d8+3+2d6", "1d8+2d6+3")]
        [TestCase("d20", "1d20")]
        [TestCase("D6-1", "1d6-1")]
        [TestCase("5", "5")]
        public void Parse_RoundTrips(string input, string expected)
        {
            Assert.That(DiceExpression.Parse(input).ToString(), Is.EqualTo(expected));
        }

        [TestCase("")]
        [TestCase("abc")]
        [TestCase("1d")]
        [TestCase("1d0")]
        [TestCase("0d6")]
        [TestCase("1d6+")]
        [TestCase("-1d6")]
        [TestCase("1d6 3")]
        public void TryParse_Invalid_ReturnsFalse(string input)
        {
            Assert.That(DiceExpression.TryParse(input, out _), Is.False);
        }

        [Test]
        public void WithBonus_AddsToExistingBonus()
        {
            Assert.That(DiceExpression.Parse("1d8+3").WithBonus(2).ToString(), Is.EqualTo("1d8+5"));
        }
    }
}
