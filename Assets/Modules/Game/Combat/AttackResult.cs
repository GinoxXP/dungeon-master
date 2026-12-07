using DungeonMaster.Game.Characters;

namespace DungeonMaster.Game.Combat
{
    public sealed class AttackResult
    {
        public AttackResult(
            Character attacker, Character target, int naturalRoll, int attackTotal,
            int targetArmorClass, bool hit, int damage, bool targetKilled)
        {
            Attacker = attacker;
            Target = target;
            NaturalRoll = naturalRoll;
            AttackTotal = attackTotal;
            TargetArmorClass = targetArmorClass;
            Hit = hit;
            Damage = damage;
            TargetKilled = targetKilled;
        }

        public Character Attacker { get; }

        public Character Target { get; }

        public int NaturalRoll { get; }

        public int AttackTotal { get; }

        public int TargetArmorClass { get; }

        public bool Hit { get; }

        public int Damage { get; }

        public bool TargetKilled { get; }
    }
}
