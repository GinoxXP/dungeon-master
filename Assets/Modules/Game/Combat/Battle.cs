using System;
using System.Collections.Generic;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Parties;
using DungeonMaster.Game.Characters;
using DungeonMaster.Game.Rules;

namespace DungeonMaster.Game.Combat
{
    public sealed class Battle
    {
        public const int DefaultMaxRounds = 100;

        private readonly IRandom random;
        private readonly AttackResolver resolver;
        private readonly int bossAttacksPerRound;

        public Battle(IRandom random, BalanceSettings settings = null)
        {
            bossAttacksPerRound = Math.Max(1, (settings ?? new BalanceSettings()).BossAttacksPerRound);
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            resolver = new AttackResolver(random);
        }

        public BattleResult Fight(Party party, Boss boss, int maxRounds = DefaultMaxRounds)
        {
            if (party == null)
            {
                throw new ArgumentNullException(nameof(party));
            }

            if (boss == null)
            {
                throw new ArgumentNullException(nameof(boss));
            }

            var attacks = new List<AttackResult>();
            var rounds = 0;
            while (boss.IsAlive && !party.IsDefeated && rounds < maxRounds)
            {
                rounds++;
                foreach (var hero in party.Members)
                {
                    if (!hero.IsAlive)
                    {
                        continue;
                    }

                    attacks.Add(resolver.Resolve(hero, boss));
                    if (!boss.IsAlive)
                    {
                        break;
                    }
                }

                if (!boss.IsAlive)
                {
                    break;
                }

                for (var i = 0; i < bossAttacksPerRound; i++)
                {
                    var alive = party.AliveMembers;
                    if (alive.Count == 0)
                    {
                        break;
                    }

                    attacks.Add(resolver.Resolve(boss, random.Pick(alive)));
                }
            }

            return new BattleResult(boss.IsAlive, rounds, attacks);
        }
    }
}
