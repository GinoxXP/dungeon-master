using DungeonMaster.Game.Traps;

namespace DungeonMaster.Game.Cards
{
    public sealed class TrapCard : Card
    {
        public TrapCard(int id, TrapType trap) : base(id)
        {
            Trap = trap;
        }

        public override CardKind Kind => CardKind.Trap;

        public TrapType Trap { get; }

        public TrapDefinition Definition => TrapCatalog.Get(Trap);
    }
}
