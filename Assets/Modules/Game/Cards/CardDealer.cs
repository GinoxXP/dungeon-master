using System;
using System.Collections.Generic;
using DungeonMaster.Core.Hex;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Traps;

namespace DungeonMaster.Game.Cards
{
    /// <summary>Создаёт карты и раздаёт их в руку с учётом лимитов.</summary>
    public sealed class CardDealer
    {
        public const int InitialPassages = 7;
        public const int InitialTraps = 3;
        public const int RoundPassages = 3;
        public const int RoundTraps = 2;

        // Количество открытых краёв 2..6 с весами 35:35:15:10:5.
        private static readonly int[] EdgeCountWeights = { 35, 35, 15, 10, 5 };

        private static readonly TrapType[] TrapTypes = (TrapType[])Enum.GetValues(typeof(TrapType));

        private readonly IRandom random;
        private int nextId = 1;

        public CardDealer(IRandom random)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public PassageCard CreatePassage()
        {
            var edgeCount = PassageCard.MinEdges + random.PickWeightedIndex(EdgeCountWeights);

            // Частичный Фишер-Йетс: равномерное подмножество нужного размера.
            var directions = new int[HexDirectionExtensions.Count];
            for (var i = 0; i < directions.Length; i++)
            {
                directions[i] = i;
            }

            var mask = 0;
            for (var i = 0; i < edgeCount; i++)
            {
                var j = random.Next(i, directions.Length);
                var swap = directions[i];
                directions[i] = directions[j];
                directions[j] = swap;
                mask |= 1 << directions[i];
            }

            return new PassageCard(nextId++, new HexEdges(mask));
        }

        public TrapCard CreateTrap()
        {
            return new TrapCard(nextId++, random.Pick(TrapTypes));
        }

        public IReadOnlyList<Card> Deal(Hand hand, int passages, int traps)
        {
            if (hand == null)
            {
                throw new ArgumentNullException(nameof(hand));
            }

            var dealt = new List<Card>();
            var passageCount = Math.Min(passages, Hand.MaxPassages - hand.Passages.Count);
            for (var i = 0; i < passageCount; i++)
            {
                var card = CreatePassage();
                if (hand.TryAdd(card))
                {
                    dealt.Add(card);
                }
            }

            var trapCount = Math.Min(traps, Hand.MaxTraps - hand.Traps.Count);
            for (var i = 0; i < trapCount; i++)
            {
                var card = CreateTrap();
                if (hand.TryAdd(card))
                {
                    dealt.Add(card);
                }
            }

            return dealt;
        }

        public IReadOnlyList<Card> DealInitial(Hand hand) => Deal(hand, InitialPassages, InitialTraps);

        public IReadOnlyList<Card> DealRound(Hand hand) => Deal(hand, RoundPassages, RoundTraps);
    }
}
