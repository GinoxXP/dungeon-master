using System;
using System.Collections.Generic;
using System.Linq;
using DungeonMaster.Core.Hex;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Cards;
using DungeonMaster.Game.Traps;
using NUnit.Framework;

namespace DungeonMaster.Game.Tests.Cards
{
    [TestFixture]
    public class CardTests
    {
        private static PassageCard Passage(int id) => new PassageCard(id, HexEdges.Of(HexDirection.East, HexDirection.West));

        [Test]
        public void PassageCard_RejectsFewerThanTwoEdges()
        {
            Assert.Throws<ArgumentException>(() => new PassageCard(1, HexEdges.None));
            Assert.Throws<ArgumentException>(() => new PassageCard(1, HexEdges.Of(HexDirection.East)));
        }

        [Test]
        public void PassageCard_AcceptsTwoToSixEdges()
        {
            Assert.DoesNotThrow(() => new PassageCard(1, HexEdges.All));
            Assert.DoesNotThrow(() => new PassageCard(1, HexEdges.Of(HexDirection.East, HexDirection.West)));
        }

        [Test]
        public void PassageCard_Rotate_ShiftsExits()
        {
            var card = new PassageCard(1, HexEdges.Of(HexDirection.East, HexDirection.West));

            card.Rotate(1);

            Assert.That(card.Exits, Is.EqualTo(HexEdges.Of(HexDirection.SouthEast, HexDirection.NorthWest)));
            Assert.That(card.Kind, Is.EqualTo(CardKind.Passage));
        }

        [Test]
        public void PassageCard_RotateFullCircle_RestoresExits()
        {
            var original = HexEdges.Of(HexDirection.East, HexDirection.SouthEast, HexDirection.West);
            var card = new PassageCard(1, original);

            card.Rotate(6);

            Assert.That(card.Exits, Is.EqualTo(original));
            Assert.That(card.Exits.Count, Is.EqualTo(3));
        }

        [Test]
        public void TrapCard_ExposesDefinition()
        {
            var card = new TrapCard(3, TrapType.GasCylinder);

            Assert.That(card.Kind, Is.EqualTo(CardKind.Trap));
            Assert.That(card.Trap, Is.EqualTo(TrapType.GasCylinder));
            Assert.That(card.Definition, Is.SameAs(TrapCatalog.Get(TrapType.GasCylinder)));
        }

        [Test]
        public void Hand_LimitsPassagesAndTrapsIndependently()
        {
            var hand = new Hand();
            for (var i = 0; i < Hand.MaxPassages; i++)
            {
                Assert.That(hand.TryAdd(Passage(i + 1)), Is.True);
            }

            var extraPassage = Passage(100);
            Assert.That(hand.CanAdd(extraPassage), Is.False);
            Assert.That(hand.TryAdd(extraPassage), Is.False);
            Assert.That(hand.Passages.Count, Is.EqualTo(Hand.MaxPassages));

            var trap = new TrapCard(200, TrapType.FloorRune);
            Assert.That(hand.CanAdd(trap), Is.True);
            for (var i = 0; i < Hand.MaxTraps; i++)
            {
                Assert.That(hand.TryAdd(new TrapCard(300 + i, TrapType.FloorRune)), Is.True);
            }

            Assert.That(hand.TryAdd(trap), Is.False);
            Assert.That(hand.Traps.Count, Is.EqualTo(Hand.MaxTraps));
        }

        [Test]
        public void Hand_Remove_FreesSlot()
        {
            var hand = new Hand();
            var cards = Enumerable.Range(1, 5).Select(Passage).ToList();
            foreach (var card in cards)
            {
                hand.TryAdd(card);
            }

            Assert.That(hand.Remove(cards[2]), Is.True);
            Assert.That(hand.Remove(cards[2]), Is.False);
            Assert.That(hand.Passages.Count, Is.EqualTo(4));
            Assert.That(hand.CanAdd(Passage(50)), Is.True);
        }

        [Test]
        public void Hand_Find_ReturnsCardOrNull()
        {
            var hand = new Hand();
            var passage = Passage(1);
            var trap = new TrapCard(2, TrapType.CeilingNet);
            hand.TryAdd(passage);
            hand.TryAdd(trap);

            Assert.That(hand.Find(1), Is.SameAs(passage));
            Assert.That(hand.Find(2), Is.SameAs(trap));
            Assert.That(hand.Find(3), Is.Null);
        }

        [Test]
        public void Hand_Changed_RaisedOnAddAndRemoveOnly()
        {
            var hand = new Hand();
            var count = 0;
            hand.Changed += () => count++;
            var card = Passage(1);

            hand.TryAdd(card);
            Assert.That(count, Is.EqualTo(1));

            hand.TryAdd(card); // дубликат отклонён
            Assert.That(count, Is.EqualTo(1));

            hand.Remove(card);
            Assert.That(count, Is.EqualTo(2));

            hand.Remove(card); // уже нет
            Assert.That(count, Is.EqualTo(2));
        }

        [Test]
        public void Dealer_Initial_Gives7PassagesAnd3Traps()
        {
            var hand = new Hand();
            var dealer = new CardDealer(new SeededRandom(1));

            var dealt = dealer.DealInitial(hand);

            Assert.That(dealt.Count, Is.EqualTo(10));
            Assert.That(hand.Passages.Count, Is.EqualTo(7));
            Assert.That(hand.Traps.Count, Is.EqualTo(3));
        }

        [Test]
        public void Dealer_RoundAfterInitial_RespectsLimits()
        {
            var hand = new Hand();
            var dealer = new CardDealer(new SeededRandom(2));
            dealer.DealInitial(hand);

            var dealt = dealer.DealRound(hand);

            Assert.That(dealt.OfType<PassageCard>().Count(), Is.EqualTo(0));
            Assert.That(dealt.OfType<TrapCard>().Count(), Is.EqualTo(2));
            Assert.That(hand.Passages.Count, Is.EqualTo(7));
            Assert.That(hand.Traps.Count, Is.EqualTo(5));
        }

        [Test]
        public void Dealer_Round_OnEmptyHand_Gives3And2()
        {
            var hand = new Hand();
            var dealer = new CardDealer(new SeededRandom(3));

            dealer.DealRound(hand);

            Assert.That(hand.Passages.Count, Is.EqualTo(3));
            Assert.That(hand.Traps.Count, Is.EqualTo(2));
        }

        [Test]
        public void Dealer_Deal_CreatesOnlyAsManyAsFit()
        {
            var hand = new Hand();
            var dealer = new CardDealer(new SeededRandom(4));

            var dealt = dealer.Deal(hand, 10, 10);

            Assert.That(dealt.Count, Is.EqualTo(Hand.MaxPassages + Hand.MaxTraps));
            Assert.That(hand.Passages.Count, Is.EqualTo(Hand.MaxPassages));
            Assert.That(hand.Traps.Count, Is.EqualTo(Hand.MaxTraps));
        }

        [Test]
        public void Dealer_Passages_AlwaysHaveTwoToSixEdges()
        {
            var dealer = new CardDealer(new SeededRandom(5));

            for (var i = 0; i < 1000; i++)
            {
                var count = dealer.CreatePassage().Exits.Count;
                Assert.That(count, Is.InRange(2, 6));
            }
        }

        [Test]
        public void Dealer_EdgeCountDistribution_MatchesWeights()
        {
            var dealer = new CardDealer(new SeededRandom(12345));
            const int samples = 20000;
            var counts = new int[7];
            for (var i = 0; i < samples; i++)
            {
                counts[dealer.CreatePassage().Exits.Count]++;
            }

            var expected = new Dictionary<int, double> { { 2, 0.35 }, { 3, 0.35 }, { 4, 0.15 }, { 5, 0.10 }, { 6, 0.05 } };
            foreach (var pair in expected)
            {
                Assert.That(counts[pair.Key] / (double)samples, Is.EqualTo(pair.Value).Within(0.03), "edges=" + pair.Key);
            }
        }

        [Test]
        public void Dealer_EdgeSubsets_AreRoughlyUniform()
        {
            var dealer = new CardDealer(new SeededRandom(99));
            var perDirection = new int[6];
            var total = 0;
            for (var i = 0; i < 20000; i++)
            {
                var exits = dealer.CreatePassage().Exits;
                total += exits.Count;
                foreach (var direction in exits.Directions())
                {
                    perDirection[(int)direction]++;
                }
            }

            foreach (var n in perDirection)
            {
                Assert.That(n / (double)total, Is.EqualTo(1.0 / 6).Within(0.02));
            }
        }

        [Test]
        public void Dealer_Ids_AreUniqueAndStartAtOne()
        {
            var dealer = new CardDealer(new SeededRandom(6));
            var ids = new List<int>();
            for (var i = 0; i < 50; i++)
            {
                ids.Add(dealer.CreatePassage().Id);
                ids.Add(dealer.CreateTrap().Id);
            }

            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Count));
            Assert.That(ids.Min(), Is.EqualTo(1));
        }

        [Test]
        public void Dealer_Traps_CoverAllTypes()
        {
            var dealer = new CardDealer(new SeededRandom(8));
            var seen = new HashSet<TrapType>();
            for (var i = 0; i < 500; i++)
            {
                seen.Add(dealer.CreateTrap().Trap);
            }

            Assert.That(seen.Count, Is.EqualTo(8));
        }

        [Test]
        public void Dealer_ScriptedRandom_PicksEdgesAndTrap()
        {
            // Вес: Next(0,100)=0 -> индекс 0 -> 2 края. Фишер-Йетс: Next(0,6)=0, Next(1,6)=1 -> East, SouthEast.
            var dealer = new CardDealer(new ScriptedRandom(new[] { 0, 0, 1, 7 }));

            var passage = dealer.CreatePassage();
            var trap = dealer.CreateTrap();

            Assert.That(passage.Exits, Is.EqualTo(HexEdges.Of(HexDirection.East, HexDirection.SouthEast)));
            Assert.That(trap.Trap, Is.EqualTo(TrapType.FragileSlab));
        }
    }
}
