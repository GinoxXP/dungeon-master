using System;
using DungeonMaster.Core.Stats;
using NUnit.Framework;

namespace DungeonMaster.Core.Tests
{
    public class StatsTests
    {
        [TestCase(1, -5)]
        [TestCase(8, -1)]
        [TestCase(9, -1)]
        [TestCase(10, 0)]
        [TestCase(11, 0)]
        [TestCase(12, 1)]
        [TestCase(16, 3)]
        [TestCase(17, 3)]
        [TestCase(20, 5)]
        public void Modifier_MatchesDnd(int score, int expected)
        {
            Assert.That(AbilityMath.Modifier(score), Is.EqualTo(expected));
        }

        [TestCase(1, 2)]
        [TestCase(4, 2)]
        [TestCase(5, 3)]
        [TestCase(8, 3)]
        [TestCase(9, 4)]
        [TestCase(13, 5)]
        [TestCase(16, 5)]
        [TestCase(17, 6)]
        [TestCase(20, 6)]
        public void ProficiencyBonus_ByLevel(int level, int expected)
        {
            Assert.That(AbilityMath.ProficiencyBonus(level), Is.EqualTo(expected));
        }

        [TestCase(0)]
        [TestCase(21)]
        public void ProficiencyBonus_OutOfRange_Throws(int level)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AbilityMath.ProficiencyBonus(level));
        }

        [Test]
        public void Scores_IndexerAndModifier()
        {
            var scores = new AbilityScores(16, 12, 14, 8, 10, 9);
            Assert.That(scores[Ability.Strength], Is.EqualTo(16));
            Assert.That(scores.Modifier(Ability.Constitution), Is.EqualTo(2));
            Assert.That(scores.Modifier(Ability.Charisma), Is.EqualTo(-1));

            var clone = scores.Clone();
            clone[Ability.Strength] = 18;
            Assert.That(scores[Ability.Strength], Is.EqualTo(16));
        }
    }
}
