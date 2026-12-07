using DungeonMaster.Core.Stats;
using DungeonMaster.Game.Rules;
using DungeonMaster.Game.Traps;
using NUnit.Framework;

namespace DungeonMaster.Game.Tests.Traps
{
    public class TrapBalanceTests
    {
        private static readonly AbilityScores Average = new AbilityScores(10, 10, 10, 10, 10, 10);

        [Test]
        public void DiceMultiplier_MultipliesDiceCount()
        {
            var settings = BalanceSettings.DesignDocLiteral();
            settings.TrapDiceMultiplier = 4;
            // d20 = 1 (провал), затем 4 кости d4 по 3.
            var resolver = new TrapResolver(new ScriptedRandom(new[] { 1, 3, 3, 3, 3 }), settings);
            var result = resolver.RollSave(TrapType.ArrowPressurePlate, Average, 1);
            Assert.That(result.Saved, Is.False);
            Assert.That(result.Damage, Is.EqualTo(12));
        }

        [TestCase(1, 1)]
        [TestCase(2, 1)]
        [TestCase(3, 2)]
        [TestCase(5, 3)]
        public void LevelStep_AddsDiceEveryStepLevels(int level, int expectedDice)
        {
            var settings = BalanceSettings.DesignDocLiteral();
            settings.TrapDiceLevelStep = 2;
            var resolver = new TrapResolver(new ScriptedRandom(new[] { 1, 4, 4, 4, 4, 4 }), settings);
            var result = resolver.RollSave(TrapType.ArrowPressurePlate, Average, level);
            Assert.That(result.Damage, Is.EqualTo(4 * expectedDice));
        }

        [Test]
        public void HalfDamageOnSave_HalvesRoundedDown()
        {
            var settings = BalanceSettings.DesignDocLiteral();
            settings.HalfDamageOnSave = true;
            var resolver = new TrapResolver(new ScriptedRandom(new[] { 20, 5 }), settings);
            var result = resolver.RollSave(TrapType.SwingingPendulum, Average, 1);
            Assert.That(result.Saved, Is.True);
            Assert.That(result.Damage, Is.EqualTo(2));
        }

        [Test]
        public void DcScalesWithLevel_UsesProficiencyBonus()
        {
            var settings = BalanceSettings.DesignDocLiteral();
            settings.TrapDcScalesWithLevel = true;
            var resolver = new TrapResolver(new ScriptedRandom(new[] { 12, 1 }), settings);
            // Уровень 9: бонус мастерства +4 → DC 12 + 2 = 14.
            var result = resolver.RollSave(TrapType.PitTrapdoor, Average, 9);
            Assert.That(result.SaveDc, Is.EqualTo(14));
            Assert.That(result.Saved, Is.False);
        }

        [Test]
        public void Defaults_AreDesignDocLiteral()
        {
            var settings = new BalanceSettings();
            Assert.That(settings.TrapDiceMultiplier, Is.EqualTo(1));
            Assert.That(settings.TrapDiceLevelStep, Is.EqualTo(0));
            Assert.That(settings.SingleUseTraps, Is.False);
            Assert.That(settings.HalfDamageOnSave, Is.False);
            Assert.That(settings.TrapDcScalesWithLevel, Is.False);
            Assert.That(settings.BossAttacksPerRound, Is.EqualTo(1));
            Assert.That(settings.PartySizeGrowsWithRound, Is.True);
            Assert.That(settings.PartySizeWeights, Is.EqualTo(new[] { 25, 25, 25, 25 }));
        }

        [Test]
        public void DefaultTrapDamage_MatchesDesignDocTable()
        {
            var settings = new BalanceSettings();
            foreach (var definition in TrapCatalog.All)
            {
                Assert.That(TrapResolver.EffectiveDamage(definition, settings, 10).ToString(),
                    Is.EqualTo(definition.Damage.ToString()), definition.DisplayName);
            }
        }

        [Test]
        public void TunedPreset_KeepsSimulatorProfile()
        {
            var settings = BalanceSettings.Tuned();
            Assert.That(settings.TrapDiceMultiplier, Is.EqualTo(4));
            Assert.That(settings.TrapDiceLevelStep, Is.EqualTo(2));
            Assert.That(settings.SingleUseTraps, Is.True);
            Assert.That(settings.HalfDamageOnSave, Is.True);
            Assert.That(settings.PartySizeGrowsWithRound, Is.False);
            Assert.That(settings.PartySizeWeights, Is.EqualTo(new[] { 5, 20, 35, 40 }));
        }
    }
}
