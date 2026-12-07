using System.Linq;
using DungeonMaster.Core.Random;
using DungeonMaster.Core.Stats;
using DungeonMaster.Game.Rules;
using DungeonMaster.Game.Traps;
using NUnit.Framework;

namespace DungeonMaster.Game.Tests.Traps
{
    [TestFixture]
    public class TrapTests
    {
        private static AbilityScores Scores(int dex = 10, int con = 10) => new AbilityScores(10, dex, con, 10, 10, 10);

        [TestCase(TrapType.ArrowPressurePlate, "Нажимная плита со стрелами", 1, 4, Ability.Dexterity, 11)]
        [TestCase(TrapType.PitTrapdoor, "Поворотный люк в яму", 1, 4, Ability.Dexterity, 12)]
        [TestCase(TrapType.SwingingPendulum, "Качающийся маятник", 1, 6, Ability.Dexterity, 12)]
        [TestCase(TrapType.RottenSpikedFloor, "Гнилой пол с шипами", 1, 4, Ability.Dexterity, 12)]
        [TestCase(TrapType.CeilingNet, "Сеть под потолком", 1, 4, Ability.Dexterity, 11)]
        [TestCase(TrapType.GasCylinder, "Газовый баллон", 1, 4, Ability.Constitution, 12)]
        [TestCase(TrapType.FloorRune, "Руна на полу", 1, 6, Ability.Dexterity, 12)]
        [TestCase(TrapType.FragileSlab, "Хрупкая плита", 1, 6, Ability.Dexterity, 12)]
        public void Catalog_HasDocValues(TrapType type, string name, int min, int max, Ability ability, int dc)
        {
            var def = TrapCatalog.Get(type);

            Assert.That(def.Type, Is.EqualTo(type));
            Assert.That(def.DisplayName, Is.EqualTo(name));
            Assert.That(def.Damage.Min, Is.EqualTo(min));
            Assert.That(def.Damage.Max, Is.EqualTo(max));
            Assert.That(def.SaveAbility, Is.EqualTo(ability));
            Assert.That(def.SaveDc, Is.EqualTo(dc));
        }

        [Test]
        public void Catalog_ContainsAllEightTypes()
        {
            Assert.That(TrapCatalog.All.Count, Is.EqualTo(8));
            Assert.That(TrapCatalog.All.Select(d => d.Type).Distinct().Count(), Is.EqualTo(8));
        }

        [Test]
        public void RollSave_Success_RollsNoDamage()
        {
            // d20 = 15, +0 мод, DC 11 -> успех. Очередь damage не должна быть задействована.
            var resolver = new TrapResolver(new ScriptedRandom(new[] { 15, 4 }), BalanceSettings.DesignDocLiteral());

            var result = resolver.RollSave(TrapType.ArrowPressurePlate, Scores());

            Assert.That(result.Saved, Is.True);
            Assert.That(result.Damage, Is.EqualTo(0));
            Assert.That(result.NaturalRoll, Is.EqualTo(15));
            Assert.That(result.SaveTotal, Is.EqualTo(15));
            Assert.That(result.SaveDc, Is.EqualTo(11));
            Assert.That(result.Trap, Is.EqualTo(TrapType.ArrowPressurePlate));
        }

        [Test]
        public void RollSave_Success_DoesNotConsumeDamageRoll()
        {
            var random = new CountingRandom(new ScriptedRandom(new[] { 20 }));
            var resolver = new TrapResolver(random, BalanceSettings.DesignDocLiteral());

            resolver.RollSave(TrapType.PitTrapdoor, Scores());

            Assert.That(random.Calls, Is.EqualTo(1));
        }

        [Test]
        public void RollSave_Failure_DealsDamageWithinDiceRange()
        {
            // d20 = 5 -> провал; урон 1d6 = 3.
            var resolver = new TrapResolver(new ScriptedRandom(new[] { 5, 3 }), BalanceSettings.DesignDocLiteral());

            var result = resolver.RollSave(TrapType.SwingingPendulum, Scores());

            Assert.That(result.Saved, Is.False);
            Assert.That(result.Damage, Is.EqualTo(3));
        }

        [Test]
        public void RollSave_Failure_DamageAlwaysInRange()
        {
            var resolver = new TrapResolver(new SeededRandom(7), BalanceSettings.DesignDocLiteral());
            var weak = Scores(dex: 1);

            for (var i = 0; i < 500; i++)
            {
                var result = resolver.RollSave(TrapType.FloorRune, weak);
                if (result.Saved)
                {
                    Assert.That(result.Damage, Is.EqualTo(0));
                }
                else
                {
                    Assert.That(result.Damage, Is.InRange(1, 6));
                }
            }
        }

        [Test]
        public void RollSave_UsesAbilityModifier()
        {
            // Dex 16 -> +3. 9 + 3 = 12 >= DC 12 -> успех.
            var resolver = new TrapResolver(new ScriptedRandom(new[] { 9 }), BalanceSettings.DesignDocLiteral());

            var result = resolver.RollSave(TrapType.PitTrapdoor, Scores(dex: 16));

            Assert.That(result.NaturalRoll, Is.EqualTo(9));
            Assert.That(result.SaveTotal, Is.EqualTo(12));
            Assert.That(result.Saved, Is.True);
        }

        [Test]
        public void RollSave_NegativeModifier_CanFailEvenAtDc()
        {
            // Dex 8 -> -1. 12 - 1 = 11 < DC 12 -> провал.
            var resolver = new TrapResolver(new ScriptedRandom(new[] { 12, 2 }), BalanceSettings.DesignDocLiteral());

            var result = resolver.RollSave(TrapType.PitTrapdoor, Scores(dex: 8));

            Assert.That(result.SaveTotal, Is.EqualTo(11));
            Assert.That(result.Saved, Is.False);
            Assert.That(result.Damage, Is.EqualTo(2));
        }

        [Test]
        public void RollSave_GasCylinder_UsesConstitution()
        {
            // Dex 20 (+5) не должен помогать; Con 14 (+2): 10 + 2 = 12 >= 12.
            var resolver = new TrapResolver(new ScriptedRandom(new[] { 10 }), BalanceSettings.DesignDocLiteral());

            var result = resolver.RollSave(TrapType.GasCylinder, Scores(dex: 20, con: 14));

            Assert.That(result.SaveTotal, Is.EqualTo(12));
            Assert.That(result.Saved, Is.True);

            var resolver2 = new TrapResolver(new ScriptedRandom(new[] { 10, 1 }), BalanceSettings.DesignDocLiteral());
            var failed = resolver2.RollSave(TrapType.GasCylinder, Scores(dex: 20, con: 10));

            Assert.That(failed.SaveTotal, Is.EqualTo(10));
            Assert.That(failed.Saved, Is.False);
        }

        private sealed class CountingRandom : IRandom
        {
            private readonly IRandom inner;

            public CountingRandom(IRandom inner)
            {
                this.inner = inner;
            }

            public int Calls { get; private set; }

            public int Next(int minInclusive, int maxExclusive)
            {
                Calls++;
                return inner.Next(minInclusive, maxExclusive);
            }

            public double NextDouble()
            {
                Calls++;
                return inner.NextDouble();
            }
        }
    }
}
