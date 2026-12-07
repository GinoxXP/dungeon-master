using System;
using System.Linq;
using DungeonMaster.Core.Dice;
using DungeonMaster.Core.Random;
using DungeonMaster.Core.Stats;
using DungeonMaster.Game.Characters;
using NUnit.Framework;

namespace DungeonMaster.Game.Tests.Characters
{
    [TestFixture]
    public class CharacterTests
    {
        private static readonly CharacterClass[] AllClasses =
        {
            CharacterClass.Barbarian, CharacterClass.Fighter, CharacterClass.Wizard, CharacterClass.Rogue,
        };

        private static CharacterFactory MinFactory() => new CharacterFactory(new ScriptedRandom());

        [TestCase(CharacterClass.Fighter, 31)]
        [TestCase(CharacterClass.Barbarian, 35)]
        [TestCase(CharacterClass.Rogue, 24)]
        [TestCase(CharacterClass.Wizard, 20)]
        public void BossHpAtLevel3(CharacterClass cls, int expectedHp)
        {
            var boss = new CharacterFactory(new SeededRandom(1)).CreateBoss(cls);

            Assert.That(boss.Level, Is.EqualTo(3));
            Assert.That(boss.MaxHp, Is.EqualTo(expectedHp));
            Assert.That(boss.CurrentHp, Is.EqualTo(expectedHp));
        }

        [Test]
        public void HitPointsFormula()
        {
            Assert.That(HitPoints.Compute(Die.D(12), 1, 2), Is.EqualTo(14));
            Assert.That(HitPoints.Compute(Die.D(10), 3, 3), Is.EqualTo(31));
            Assert.That(HitPoints.Compute(Die.D(6), 1, -5), Is.EqualTo(1));
            Assert.That(HitPoints.Compute(Die.D(6), 2, -5), Is.EqualTo(1));
        }

        [Test]
        public void ClassCatalogData()
        {
            Assert.That(ClassCatalog.All.Count, Is.EqualTo(4));
            Assert.That(ClassCatalog.Get(CharacterClass.Barbarian).DisplayName, Is.EqualTo("Варвар"));
            Assert.That(ClassCatalog.Get(CharacterClass.Fighter).HitDie.Sides, Is.EqualTo(10));
            Assert.That(ClassCatalog.Get(CharacterClass.Wizard).AttackAbility, Is.EqualTo(Ability.Intelligence));
            Assert.That(ClassCatalog.Get(CharacterClass.Rogue).BossDamage.Max, Is.EqualTo(8 + 3 + 12));
            Assert.That(ClassCatalog.Get(CharacterClass.Wizard).HeroDamage.Max, Is.EqualTo(15));
        }

        [Test]
        public void HeroAndBossDamageUseDifferentExpressions()
        {
            var factory = MinFactory();
            var hero = factory.CreateHero(CharacterClass.Rogue, 1);
            var boss = factory.CreateBoss(CharacterClass.Rogue);

            Assert.That(hero.Damage.Max, Is.EqualTo(11));
            Assert.That(boss.Damage.Max, Is.EqualTo(23));
        }

        [Test]
        public void HeroAbilitiesWithinRangesForAllSeeds()
        {
            foreach (var cls in AllClasses)
            {
                for (var seed = 0; seed < 300; seed++)
                {
                    var hero = new CharacterFactory(new SeededRandom(seed)).CreateHero(cls, 1);
                    AssertHeroRanges(hero, cls, $"{cls} seed {seed}");
                }
            }
        }

        private static void AssertHeroRanges(Hero hero, CharacterClass cls, string context)
        {
            var a = hero.Abilities;
            void In(Ability ability, int min, int max)
            {
                Assert.That(a[ability], Is.InRange(min, max), $"{context}: {ability}");
            }

            switch (cls)
            {
                case CharacterClass.Barbarian:
                    In(Ability.Strength, 16, 17);
                    In(Ability.Constitution, 15, 17);
                    In(Ability.Dexterity, 12, 14);
                    In(Ability.Intelligence, 8, 10);
                    In(Ability.Charisma, 8, 10);
                    In(Ability.Wisdom, 8, 12);
                    break;
                case CharacterClass.Fighter:
                    In(Ability.Constitution, 14, 16);
                    In(Ability.Wisdom, 10, 12);
                    In(Ability.Intelligence, 8, 10);
                    In(Ability.Charisma, 8, 10);
                    if (hero.AttackAbility == Ability.Dexterity)
                    {
                        In(Ability.Dexterity, 16, 17);
                        In(Ability.Strength, 8, 12);
                    }
                    else
                    {
                        Assert.That(hero.AttackAbility, Is.EqualTo(Ability.Strength), context);
                        In(Ability.Strength, 16, 17);
                        In(Ability.Dexterity, 8, 12);
                    }

                    break;
                case CharacterClass.Wizard:
                    In(Ability.Intelligence, 16, 17);
                    In(Ability.Dexterity, 14, 16);
                    In(Ability.Constitution, 13, 15);
                    In(Ability.Strength, 8, 10);
                    In(Ability.Charisma, 8, 10);
                    In(Ability.Wisdom, 8, 12);
                    break;
                case CharacterClass.Rogue:
                    In(Ability.Dexterity, 16, 17);
                    In(Ability.Intelligence, 12, 14);
                    In(Ability.Charisma, 12, 14);
                    In(Ability.Wisdom, 12, 14);
                    In(Ability.Constitution, 13, 14);
                    In(Ability.Strength, 8, 10);
                    break;
            }
        }

        [Test]
        public void FinesseFighterBothBranches()
        {
            var finesse = new CharacterFactory(new ScriptedRandom(doubles: new[] { 0.1 })).CreateHero(CharacterClass.Fighter, 1);
            var strong = new CharacterFactory(new ScriptedRandom(doubles: new[] { 0.9 })).CreateHero(CharacterClass.Fighter, 1);

            Assert.That(finesse.AttackAbility, Is.EqualTo(Ability.Dexterity));
            Assert.That(finesse.Abilities[Ability.Dexterity], Is.InRange(16, 17));
            Assert.That(strong.AttackAbility, Is.EqualTo(Ability.Strength));
            Assert.That(strong.Abilities[Ability.Strength], Is.InRange(16, 17));

            var attackAbilities = Enumerable.Range(0, 100)
                .Select(seed => new CharacterFactory(new SeededRandom(seed)).CreateHero(CharacterClass.Fighter, 1).AttackAbility)
                .Distinct()
                .ToList();
            Assert.That(attackAbilities, Is.EquivalentTo(new[] { Ability.Strength, Ability.Dexterity }));
        }

        [Test]
        public void BossAbilitiesPerClass()
        {
            var factory = new CharacterFactory(new SeededRandom(7));
            var fighter = factory.CreateBoss(CharacterClass.Fighter, 1);
            var barbarian = factory.CreateBoss(CharacterClass.Barbarian, 1);
            var rogue = factory.CreateBoss(CharacterClass.Rogue, 1);
            var wizard = factory.CreateBoss(CharacterClass.Wizard, 1);

            Assert.That(fighter.Abilities[Ability.Strength], Is.EqualTo(16));
            Assert.That(fighter.Abilities[Ability.Constitution], Is.EqualTo(16));
            Assert.That(fighter.Abilities[Ability.Dexterity], Is.EqualTo(12));
            Assert.That(barbarian.Abilities[Ability.Dexterity], Is.EqualTo(14));
            Assert.That(barbarian.Abilities[Ability.Intelligence], Is.InRange(8, 10));
            Assert.That(rogue.Abilities[Ability.Dexterity], Is.EqualTo(16));
            Assert.That(rogue.Abilities[Ability.Wisdom], Is.EqualTo(14));
            Assert.That(rogue.Abilities[Ability.Charisma], Is.EqualTo(14));
            Assert.That(wizard.Abilities[Ability.Intelligence], Is.EqualTo(16));
            Assert.That(wizard.Abilities[Ability.Dexterity], Is.EqualTo(14));
            Assert.That(wizard.AttackAbility, Is.EqualTo(Ability.Intelligence));
        }

        [Test]
        public void LevelUpAppliesAbilityScoreIncreaseAtLevel4()
        {
            var hero = MinFactory().CreateHero(CharacterClass.Barbarian, 3);
            Assert.That(hero.Abilities[Ability.Strength], Is.EqualTo(16));

            hero.LevelUp();

            Assert.That(hero.Level, Is.EqualTo(4));
            Assert.That(hero.Abilities[Ability.Strength], Is.EqualTo(18));
        }

        [Test]
        public void LevelUpAppliesAbilityScoreIncreaseAtEveryThreshold()
        {
            var expected = new[] { 4, 8, 12, 16, 19 };
            var hero = MinFactory().CreateHero(CharacterClass.Wizard, 1);
            var previous = hero.Abilities[Ability.Intelligence];
            while (hero.Level < 20)
            {
                hero.LevelUp();
                var current = hero.Abilities[Ability.Intelligence];
                var shouldRise = expected.Contains(hero.Level) && previous < 20;
                Assert.That(current > previous, Is.EqualTo(shouldRise), $"level {hero.Level}");
                previous = current;
            }

            Assert.That(hero.Abilities[Ability.Intelligence], Is.EqualTo(20));
        }

        [Test]
        public void LevelUpGrowsHitPointsAndCurrentHp()
        {
            var hero = MinFactory().CreateHero(CharacterClass.Barbarian, 1);
            Assert.That(hero.MaxHp, Is.EqualTo(14)); // d12 + CON 15 (+2)
            hero.TakeDamage(4);

            hero.LevelUp();

            Assert.That(hero.MaxHp, Is.EqualTo(12 + 7 + 2 * 2));
            Assert.That(hero.CurrentHp, Is.EqualTo(10 + 9));
        }

        [Test]
        public void LevelUpDoesNotReviveDeadCharacter()
        {
            var hero = MinFactory().CreateHero(CharacterClass.Fighter, 1);
            hero.TakeDamage(hero.MaxHp);

            hero.LevelUp();

            Assert.That(hero.IsAlive, Is.False);
            Assert.That(hero.CurrentHp, Is.EqualTo(0));
        }

        [Test]
        public void LevelIsCappedAt20()
        {
            var hero = MinFactory().CreateHero(CharacterClass.Barbarian, 20);
            var hp = hero.MaxHp;

            hero.LevelUp();

            Assert.That(hero.Level, Is.EqualTo(20));
            Assert.That(hero.MaxHp, Is.EqualTo(hp));
            Assert.That(hero.Abilities[Ability.Strength], Is.EqualTo(20));
            Assert.That(hero.ProficiencyBonus, Is.EqualTo(6));
        }

        [Test]
        public void InvalidLevelThrows()
        {
            var factory = MinFactory();
            Assert.Throws<ArgumentOutOfRangeException>(() => factory.CreateHero(CharacterClass.Fighter, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => factory.CreateBoss(CharacterClass.Fighter, 21));
        }

        [Test]
        public void TakeDamageClampsAtZeroAndKills()
        {
            var hero = MinFactory().CreateHero(CharacterClass.Wizard, 1);

            hero.TakeDamage(1);
            Assert.That(hero.CurrentHp, Is.EqualTo(hero.MaxHp - 1));
            Assert.That(hero.IsAlive, Is.True);

            hero.TakeDamage(1000);
            Assert.That(hero.CurrentHp, Is.EqualTo(0));
            Assert.That(hero.IsAlive, Is.False);
        }

        [Test]
        public void TakeDamageNegativeThrows()
        {
            var hero = MinFactory().CreateHero(CharacterClass.Wizard, 1);
            Assert.Throws<ArgumentOutOfRangeException>(() => hero.TakeDamage(-1));
        }

        [Test]
        public void RestoreFullHp()
        {
            var boss = MinFactory().CreateBoss(CharacterClass.Fighter);
            boss.TakeDamage(boss.MaxHp);

            boss.RestoreFullHp();

            Assert.That(boss.CurrentHp, Is.EqualTo(boss.MaxHp));
            Assert.That(boss.IsAlive, Is.True);
        }

        [Test]
        public void ArmorClassSpeedAndAttackModifier()
        {
            var factory = MinFactory();
            var rogue = factory.CreateHero(CharacterClass.Rogue, 1); // DEX 16
            var wizard = factory.CreateHero(CharacterClass.Wizard, 5); // INT 16, DEX 14

            Assert.That(rogue.ArmorClass, Is.EqualTo(13));
            Assert.That(rogue.Speed, Is.EqualTo(30));
            Assert.That(rogue.AttackAbility, Is.EqualTo(Ability.Dexterity));
            Assert.That(rogue.AttackModifier, Is.EqualTo(3 + 2));
            Assert.That(wizard.ArmorClass, Is.EqualTo(12));
            Assert.That(wizard.ProficiencyBonus, Is.EqualTo(3));
            Assert.That(wizard.AttackModifier, Is.EqualTo(4 + 3)); // INT 18 after ASI at 4
        }

        [Test]
        public void IdsAreUniquePerFactoryAndStartAtOne()
        {
            var factory = MinFactory();
            var hero = factory.CreateHero(CharacterClass.Fighter, 1);
            var boss = factory.CreateBoss(CharacterClass.Fighter);
            var other = MinFactory().CreateHero(CharacterClass.Fighter, 1);

            Assert.That(hero.Id, Is.EqualTo(1));
            Assert.That(boss.Id, Is.EqualTo(2));
            Assert.That(other.Id, Is.EqualTo(1));
        }

        [Test]
        public void RandomCreationsProduceVariety()
        {
            var factory = new CharacterFactory(new SeededRandom(3));
            var classes = Enumerable.Range(0, 60).Select(_ => factory.CreateRandomHero(2).Class).Distinct().Count();
            var bossClasses = Enumerable.Range(0, 60).Select(_ => factory.CreateRandomBoss().Class).Distinct().Count();

            Assert.That(classes, Is.EqualTo(4));
            Assert.That(bossClasses, Is.EqualTo(4));
            Assert.That(factory.CreateRandomBoss().Name, Is.EqualTo("Повелитель подземелья"));
        }
    }
}
