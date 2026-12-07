using System;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Characters;

namespace DungeonMaster.Game.Combat
{
    public sealed class AttackResolver
    {
        private readonly IRandom random;

        public AttackResolver(IRandom random)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public AttackResult Resolve(Character attacker, Character target)
        {
            if (attacker == null)
            {
                throw new ArgumentNullException(nameof(attacker));
            }

            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            var natural = random.Range(1, 20);
            var total = natural + attacker.AttackModifier;
            var armorClass = target.ArmorClass;
            var hit = natural == 20 || (natural != 1 && total >= armorClass);
            var damage = 0;
            var killed = false;
            if (hit)
            {
                damage = Math.Max(1, attacker.Damage.Roll(random));
                var wasAlive = target.IsAlive;
                target.TakeDamage(damage);
                killed = wasAlive && !target.IsAlive;
            }

            return new AttackResult(attacker, target, natural, total, armorClass, hit, damage, killed);
        }
    }
}
