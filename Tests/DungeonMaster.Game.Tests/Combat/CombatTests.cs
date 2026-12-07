using System.Linq;
using DungeonMaster.Core.Random;
using DungeonMaster.Core.Stats;
using DungeonMaster.Game.Characters;
using DungeonMaster.Game.Combat;
using DungeonMaster.Game.Parties;
using NUnit.Framework;
using PartyModel = DungeonMaster.Game.Parties.Party;

namespace DungeonMaster.Game.Tests.Combat
{
    [TestFixture]
    public class CombatTests
    {
        private static Hero MakeHero(int str, int dex, int con, int id = 1, CharacterClass cls = CharacterClass.Fighter)
        {
            var definition = ClassCatalog.Get(cls);
            return new Hero(id, "Hero" + id, definition, new AbilityScores(str, dex, con, 10, 10, 10), Ability.Strength, 1);
        }

        private static Boss MakeBoss(int str, int dex, int con)
        {
            var definition = ClassCatalog.Get(CharacterClass.Fighter);
            return new Boss(100, "Boss", definition, new AbilityScores(str, dex, con, 10, 10, 10), Ability.Strength, 1);
        }

        private static ScriptedRandom Script(params int[] ints) => new ScriptedRandom(ints);

        [Test]
        public void NaturalTwentyAlwaysHits()
        {
            var attacker = MakeHero(1, 10, 10); // attack modifier -5 + 2
            var target = MakeHero(10, 30, 10, 2); // AC 20

            var result = new AttackResolver(Script(20)).Resolve(attacker, target);

            Assert.That(result.NaturalRoll, Is.EqualTo(20));
            Assert.That(result.Hit, Is.True);
            Assert.That(result.TargetArmorClass, Is.EqualTo(20));
            Assert.That(result.Damage, Is.GreaterThan(0));
        }

        [Test]
        public void NaturalOneAlwaysMisses()
        {
            var attacker = MakeHero(30, 10, 10); // attack modifier +10 + 2
            var target = MakeHero(10, 1, 10, 2); // AC 5

            var result = new AttackResolver(Script(1)).Resolve(attacker, target);

            Assert.That(result.Hit, Is.False);
            Assert.That(result.Damage, Is.EqualTo(0));
            Assert.That(target.CurrentHp, Is.EqualTo(target.MaxHp));
        }

        [Test]
        public void TotalComparedAgainstArmorClass()
        {
            var attacker = MakeHero(16, 10, 10); // +3 STR +2 prof = +5
            var hitTarget = MakeHero(10, 10, 10, 2); // AC 10
            var missTarget = MakeHero(10, 10, 10, 3);

            var hit = new AttackResolver(Script(5)).Resolve(attacker, hitTarget);
            var miss = new AttackResolver(Script(4)).Resolve(attacker, missTarget);

            Assert.That(hit.AttackTotal, Is.EqualTo(10));
            Assert.That(hit.Hit, Is.True);
            Assert.That(miss.AttackTotal, Is.EqualTo(9));
            Assert.That(miss.Hit, Is.False);
        }

        [Test]
        public void DamageIsRolledAndApplied()
        {
            var attacker = MakeHero(16, 10, 10); // fighter 1d8+3
            var target = MakeHero(10, 10, 10, 2);
            var before = target.CurrentHp;

            var result = new AttackResolver(Script(15, 5)).Resolve(attacker, target);

            Assert.That(result.Damage, Is.EqualTo(8));
            Assert.That(target.CurrentHp, Is.EqualTo(before - 8));
            Assert.That(result.TargetKilled, Is.False);
            Assert.That(result.Attacker, Is.SameAs(attacker));
            Assert.That(result.Target, Is.SameAs(target));
        }

        [Test]
        public void KillingBlowIsReported()
        {
            var attacker = MakeHero(16, 10, 10);
            var target = MakeHero(10, 10, 1, 2); // 1 HP minimum (d10 - 5 -> 5? use damage)
            target.TakeDamage(target.MaxHp - 1);

            var result = new AttackResolver(Script(20)).Resolve(attacker, target);

            Assert.That(result.TargetKilled, Is.True);
            Assert.That(target.IsAlive, Is.False);
        }

        [Test]
        public void BossWinsAgainstWeakParty()
        {
            var hero = MakeHero(10, 10, 1); // 1 HP (10 + (-5) = 5 -> damaged to 1)
            hero.TakeDamage(hero.MaxHp - 1);
            var boss = MakeBoss(16, 10, 10);
            // hero natural 1; pick index 0; boss natural 20
            var result = new Battle(Script(1, 0, 20)).Fight(new PartyModel(new[] { hero }), boss);

            Assert.That(result.BossWon, Is.True);
            Assert.That(result.Rounds, Is.EqualTo(1));
            Assert.That(hero.IsAlive, Is.False);
            Assert.That(boss.IsAlive, Is.True);
        }

        [Test]
        public void HeroesWinAgainstWeakenedBoss()
        {
            var hero = MakeHero(16, 10, 10);
            var boss = MakeBoss(10, 10, 10);
            boss.TakeDamage(boss.MaxHp - 1);

            var result = new Battle(Script(20)).Fight(new PartyModel(new[] { hero }), boss);

            Assert.That(result.BossWon, Is.False);
            Assert.That(result.Rounds, Is.EqualTo(1));
            Assert.That(boss.IsAlive, Is.False);
            Assert.That(result.Attacks.Count, Is.EqualTo(1));
            Assert.That(result.Attacks[0].TargetKilled, Is.True);
        }

        [Test]
        public void BossDeathStopsRemainingHeroAttacks()
        {
            var first = MakeHero(16, 10, 10, 1);
            var second = MakeHero(16, 10, 10, 2);
            var boss = MakeBoss(10, 10, 10);
            boss.TakeDamage(boss.MaxHp - 1);

            var result = new Battle(Script(20)).Fight(new PartyModel(new[] { first, second }), boss);

            Assert.That(result.Attacks.Count, Is.EqualTo(1));
            Assert.That(result.Attacks[0].Attacker, Is.SameAs(first));
        }

        [Test]
        public void BossAttacksOnlyAliveHeroes()
        {
            var dead = MakeHero(10, 10, 10, 1);
            var alive = MakeHero(10, 10, 10, 2);
            dead.TakeDamage(dead.MaxHp);
            alive.TakeDamage(alive.MaxHp - 1);
            var boss = MakeBoss(16, 10, 10);
            // alive hero natural 1; pick index 0 (of alive list); boss natural 20
            var result = new Battle(Script(1, 0, 20)).Fight(new PartyModel(new[] { dead, alive }), boss);

            var bossAttacks = result.Attacks.Where(a => a.Attacker == boss).ToList();
            Assert.That(bossAttacks.Count, Is.EqualTo(1));
            Assert.That(bossAttacks[0].Target, Is.SameAs(alive));
            Assert.That(result.Attacks.All(a => a.Attacker != dead));
            Assert.That(result.BossWon, Is.True);
        }

        [Test]
        public void MaxRoundsMeansBossWins()
        {
            var hero = MakeHero(10, 10, 10);
            var boss = MakeBoss(10, 10, 10);

            // Empty script: every roll is a natural 1, so everybody always misses.
            var result = new Battle(new ScriptedRandom()).Fight(new PartyModel(new[] { hero }), boss, 5);

            Assert.That(result.Rounds, Is.EqualTo(5));
            Assert.That(result.BossWon, Is.True);
            Assert.That(result.Attacks.Count, Is.EqualTo(10));
            Assert.That(hero.IsAlive, Is.True);
            Assert.That(boss.IsAlive, Is.True);
        }

        [Test]
        public void AttackLogOrder()
        {
            var first = MakeHero(10, 10, 10, 1);
            var second = MakeHero(10, 10, 10, 2);
            var boss = MakeBoss(10, 10, 10);

            var result = new Battle(new ScriptedRandom()).Fight(new PartyModel(new[] { first, second }), boss, 1);

            Assert.That(result.Attacks.Count, Is.EqualTo(3));
            Assert.That(result.Attacks[0].Attacker, Is.SameAs(first));
            Assert.That(result.Attacks[0].Target, Is.SameAs(boss));
            Assert.That(result.Attacks[1].Attacker, Is.SameAs(second));
            Assert.That(result.Attacks[1].Target, Is.SameAs(boss));
            Assert.That(result.Attacks[2].Attacker, Is.SameAs(boss));
            Assert.That(result.Attacks[2].Target, Is.SameAs(first));
        }

        [Test]
        public void RandomBattlesTerminateWithConsistentResult()
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var random = new SeededRandom(seed);
                var characters = new CharacterFactory(random);
                var party = new PartyFactory(characters, random).CreateRandomParty(3);
                var boss = characters.CreateRandomBoss();

                var result = new Battle(random).Fight(party, boss);

                Assert.That(result.BossWon, Is.EqualTo(boss.IsAlive), $"seed {seed}");
                if (!result.BossWon)
                {
                    Assert.That(boss.IsAlive, Is.False);
                }
            }
        }
    }
}
