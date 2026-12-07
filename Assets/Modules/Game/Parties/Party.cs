using System;
using System.Collections.Generic;
using System.Linq;
using DungeonMaster.Game.Characters;

namespace DungeonMaster.Game.Parties
{
    public sealed class Party
    {
        private readonly List<Hero> members;

        public Party(IEnumerable<Hero> members)
        {
            if (members == null)
            {
                throw new ArgumentNullException(nameof(members));
            }

            this.members = members.ToList();
            if (this.members.Count < PartyFactory.MinSize || this.members.Count > PartyFactory.MaxSize)
            {
                throw new ArgumentException(
                    $"Party must have {PartyFactory.MinSize}-{PartyFactory.MaxSize} members.", nameof(members));
            }

            if (this.members.Any(m => m == null))
            {
                throw new ArgumentException("Party members cannot be null.", nameof(members));
            }
        }

        public IReadOnlyList<Hero> Members => members;

        public IReadOnlyList<Hero> AliveMembers => members.Where(m => m.IsAlive).ToList();

        public bool IsDefeated => members.All(m => !m.IsAlive);

        public int Speed
        {
            get
            {
                var alive = members.Where(m => m.IsAlive).ToList();
                return (alive.Count > 0 ? alive : members).Min(m => m.Speed);
            }
        }

        public int Level => members.Max(m => m.Level);
    }
}
