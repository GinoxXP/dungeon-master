using System;
using DungeonMaster.Core.Random;
using DungeonMaster.Core.Stats;

namespace DungeonMaster.Game.Traps
{
    /// <summary>Бросает спасбросок цели против ловушки и считает урон (не применяя его).</summary>
    public sealed class TrapResolver
    {
        private readonly IRandom random;

        public TrapResolver(IRandom random)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public TrapSaveResult RollSave(TrapType trap, AbilityScores target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            var definition = TrapCatalog.Get(trap);
            var natural = random.Range(1, 20);
            var total = natural + target.Modifier(definition.SaveAbility);
            var saved = total >= definition.SaveDc;
            var damage = saved ? 0 : definition.Damage.Roll(random);
            return new TrapSaveResult(trap, natural, total, definition.SaveDc, saved, damage);
        }
    }
}
