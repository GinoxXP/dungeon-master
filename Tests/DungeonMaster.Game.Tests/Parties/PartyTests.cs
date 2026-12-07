using System;
using System.Linq;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Characters;
using DungeonMaster.Game.Parties;
using DungeonMaster.Game.Rules;
using NUnit.Framework;
using PartyModel = DungeonMaster.Game.Parties.Party;

namespace DungeonMaster.Game.Tests.Parties
{
    [TestFixture]
    public class PartyTests
    {
        private static CharacterFactory Factory() => new CharacterFactory(new ScriptedRandom());

        private static Hero[] Heroes(int count)
        {
            var factory = Factory();
            return Enumerable.Range(0, count).Select(_ => factory.CreateHero(CharacterClass.Fighter, 1)).ToArray();
        }

        [Test]
        public void ValidatesSize()
        {
            Assert.Throws<ArgumentException>(() => new PartyModel(Heroes(0)));
            Assert.Throws<ArgumentException>(() => new PartyModel(Heroes(5)));
            Assert.Throws<ArgumentNullException>(() => new PartyModel(null));
            Assert.DoesNotThrow(() => new PartyModel(Heroes(1)));
            Assert.DoesNotThrow(() => new PartyModel(Heroes(4)));
        }

        [Test]
        public void AliveMembersAndDefeat()
        {
            var heroes = Heroes(3);
            var party = new PartyModel(heroes);
            Assert.That(party.Members.Count, Is.EqualTo(3));
            Assert.That(party.IsDefeated, Is.False);

            heroes[1].TakeDamage(1000);
            Assert.That(party.AliveMembers, Is.EqualTo(new[] { heroes[0], heroes[2] }));
            Assert.That(party.IsDefeated, Is.False);

            heroes[0].TakeDamage(1000);
            heroes[2].TakeDamage(1000);
            Assert.That(party.AliveMembers, Is.Empty);
            Assert.That(party.IsDefeated, Is.True);
        }

        [Test]
        public void SpeedAndLevel()
        {
            var factory = Factory();
            var low = factory.CreateHero(CharacterClass.Wizard, 2);
            var high = factory.CreateHero(CharacterClass.Rogue, 5);
            var party = new PartyModel(new[] { low, high });

            Assert.That(party.Speed, Is.EqualTo(30));
            Assert.That(party.Level, Is.EqualTo(5));

            low.TakeDamage(1000);
            high.TakeDamage(1000);
            Assert.That(party.Speed, Is.EqualTo(30));
        }

        [Test]
        public void PartyFactoryProducesSizeInRangeAndLevel()
        {
            var random = new SeededRandom(11);
            var factory = new PartyFactory(new CharacterFactory(random), random);
            var sizes = Enumerable.Range(0, 200).Select(_ => factory.CreateRandomParty(4)).ToList();

            Assert.That(sizes.All(p => p.Members.Count >= PartyFactory.MinSize && p.Members.Count <= PartyFactory.MaxSize));
            Assert.That(sizes.Select(p => p.Members.Count).Distinct().Count(), Is.EqualTo(4));
            Assert.That(sizes.All(p => p.Members.All(m => m.Level == 4)));
        }

        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 3)]
        [TestCase(4, 4)]
        [TestCase(5, 4)]
        [TestCase(12, 4)]
        public void PartyForRound_SizeGrowsWithRound(int round, int expectedSize)
        {
            var random = new SeededRandom(3);
            var factory = new PartyFactory(new CharacterFactory(random), random);
            var party = factory.CreatePartyForRound(round, 2);

            Assert.That(party.Members.Count, Is.EqualTo(expectedSize));
            Assert.That(party.Members.All(m => m.Level == 2));
        }

        [Test]
        public void PartyForRound_UsesWeightsWhenGrowthDisabled()
        {
            var random = new SeededRandom(7);
            var settings = new BalanceSettings { PartySizeGrowsWithRound = false, PartySizeWeights = new[] { 0, 0, 0, 1 } };
            var factory = new PartyFactory(new CharacterFactory(random), random, settings);

            Assert.That(factory.CreatePartyForRound(1, 1).Members.Count, Is.EqualTo(4));
            Assert.Throws<ArgumentOutOfRangeException>(() => factory.CreatePartyForRound(0, 1));
        }

        [Test]
        public void PartyFactoryHeroesHaveUniqueIds()
        {
            var random = new SeededRandom(5);
            var factory = new PartyFactory(new CharacterFactory(random), random);
            var ids = Enumerable.Range(0, 20).SelectMany(_ => factory.CreateRandomParty(1).Members).Select(h => h.Id).ToList();

            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Count));
        }
    }
}
