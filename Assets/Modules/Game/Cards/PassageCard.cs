using System;
using DungeonMaster.Core.Hex;

namespace DungeonMaster.Game.Cards
{
    /// <summary>Карта прохода (гекс с 2–6 открытыми краями). Можно вращать до размещения.</summary>
    public sealed class PassageCard : Card
    {
        public const int MinEdges = 2;
        public const int MaxEdges = 6;

        public PassageCard(int id, HexEdges exits) : base(id)
        {
            if (exits.Count < MinEdges || exits.Count > MaxEdges)
            {
                throw new ArgumentException("Passage card must connect 2-6 edges.", nameof(exits));
            }

            Exits = exits;
        }

        public override CardKind Kind => CardKind.Passage;

        public HexEdges Exits { get; private set; }

        /// <summary>Поворот по часовой стрелке на <paramref name="steps"/> шагов по 60°.</summary>
        public void Rotate(int steps)
        {
            Exits = Exits.Rotate(steps);
        }
    }
}
