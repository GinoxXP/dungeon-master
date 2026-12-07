using System;
using System.Collections.Generic;

namespace DungeonMaster.Game.Cards
{
    /// <summary>Рука игрока: не более 5 карт проходов и 5 карт ловушек.</summary>
    public sealed class Hand
    {
        public const int MaxPassages = 5;
        public const int MaxTraps = 5;

        private readonly List<PassageCard> passages = new List<PassageCard>();
        private readonly List<TrapCard> traps = new List<TrapCard>();

        public event Action Changed;

        public IReadOnlyList<PassageCard> Passages => passages;

        public IReadOnlyList<TrapCard> Traps => traps;

        public bool CanAdd(Card card)
        {
            switch (card)
            {
                case PassageCard p:
                    return passages.Count < MaxPassages && !passages.Contains(p);
                case TrapCard t:
                    return traps.Count < MaxTraps && !traps.Contains(t);
                default:
                    return false;
            }
        }

        public bool TryAdd(Card card)
        {
            if (!CanAdd(card))
            {
                return false;
            }

            if (card is PassageCard passage)
            {
                passages.Add(passage);
            }
            else
            {
                traps.Add((TrapCard)card);
            }

            Changed?.Invoke();
            return true;
        }

        public bool Remove(Card card)
        {
            var removed = false;
            if (card is PassageCard passage)
            {
                removed = passages.Remove(passage);
            }
            else if (card is TrapCard trap)
            {
                removed = traps.Remove(trap);
            }

            if (removed)
            {
                Changed?.Invoke();
            }

            return removed;
        }

        public Card Find(int id)
        {
            foreach (var passage in passages)
            {
                if (passage.Id == id)
                {
                    return passage;
                }
            }

            foreach (var trap in traps)
            {
                if (trap.Id == id)
                {
                    return trap;
                }
            }

            return null;
        }
    }
}
