using System;
using System.Collections.Generic;
using System.Linq;
using DungeonMaster.Core.Hex;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Characters;
using DungeonMaster.Game.Dungeon;
using DungeonMaster.Game.Events;
using DungeonMaster.Game.Session;
using NUnit.Framework;

namespace DungeonMaster.Game.Tests.Session
{
    public class GameSessionTests
    {
        [Test]
        public void NewSession_StartsFirstRound()
        {
            var session = new GameSession(new SeededRandom(1), CharacterClass.Fighter);

            Assert.That(session.Round, Is.EqualTo(1));
            Assert.That(session.Phase, Is.EqualTo(GamePhase.Building));
            Assert.That(session.Hand.Passages.Count, Is.EqualTo(7));
            Assert.That(session.Hand.Traps.Count, Is.EqualTo(4));
            Assert.That(session.Boss.Level, Is.EqualTo(GameSession.BossStartLevel));
            Assert.That(session.Boss.MaxHp, Is.EqualTo(49));
            Assert.That(session.Party.Members.Count, Is.EqualTo(1));
            Assert.That(session.Party.Members.All(h => h.Level == 1), Is.True);
            Assert.That(session.InitialEvents.Single(), Is.TypeOf<RoundStarted>());
        }

        [Test]
        public void PlacePassage_UnknownCard_Fails()
        {
            var session = new GameSession(new SeededRandom(2));
            var result = session.PlacePassage(-1, new HexCoord(1, 0));
            Assert.That(result.Error, Is.EqualTo(CommandError.CardNotFound));
        }

        [Test]
        public void PlacePassage_WithTrapCard_FailsWithWrongKind()
        {
            var session = new GameSession(new SeededRandom(3));
            var trap = session.Hand.Traps[0];
            Assert.That(session.PlacePassage(trap.Id, new HexCoord(1, 0)).Error, Is.EqualTo(CommandError.WrongCardKind));
        }

        [Test]
        public void PlacePassage_Disconnected_FailsWithPlacementError()
        {
            var session = new GameSession(new SeededRandom(4));
            var card = session.Hand.Passages[0];
            var result = session.PlacePassage(card.Id, new HexCoord(5, 0));
            Assert.That(result.Error, Is.EqualTo(CommandError.Placement));
            Assert.That(result.PlacementError, Is.EqualTo(PlacementError.NotConnected));
            Assert.That(session.Hand.Passages.Count, Is.EqualTo(7));
        }

        [Test]
        public void PlacePassage_Valid_RemovesCardAndRaisesStateChanged()
        {
            var session = new GameSession(new SeededRandom(5));
            var changed = 0;
            session.StateChanged += () => changed++;
            var card = session.Hand.Passages[0];
            var position = session.Map.GetValidPassagePositions(card.Exits).First();

            var result = session.PlacePassage(card.Id, position);

            Assert.That(result.Success, Is.True);
            Assert.That(session.Hand.Find(card.Id), Is.Null);
            Assert.That(session.Map.IsOccupied(position), Is.True);
            Assert.That(changed, Is.EqualTo(1));
        }

        [Test]
        public void RotatePassage_RotatesCardExits()
        {
            var session = new GameSession(new SeededRandom(6));
            var card = session.Hand.Passages[0];
            var expected = card.Exits.Rotate(2);
            Assert.That(session.RotatePassage(card.Id, 2).Success, Is.True);
            Assert.That(card.Exits, Is.EqualTo(expected));
        }

        [Test]
        public void PlaceTrap_OnLair_Fails_OnPassage_Succeeds()
        {
            var session = new GameSession(new SeededRandom(7));
            var trap = session.Hand.Traps[0];
            Assert.That(session.PlaceTrap(trap.Id, HexCoord.Zero).PlacementError, Is.EqualTo(PlacementError.IsLair));

            var position = PlaceAnyPassage(session);
            Assert.That(session.PlaceTrap(trap.Id, position).Success, Is.True);
            Assert.That(session.Hand.Traps.Count, Is.EqualTo(3));
            Assert.That(session.Map.TryGetCell(position, out var cell) && cell.HasTrap, Is.True);
        }

        [Test]
        public void Ready_WithOnlyLair_GoesStraightToBattle()
        {
            var session = new GameSession(new SeededRandom(8));
            var log = session.Ready();

            Assert.That(log[0], Is.TypeOf<PartySpawned>());
            Assert.That(((PartySpawned)log[0]).At, Is.EqualTo(HexCoord.Zero));
            Assert.That(log[1], Is.TypeOf<BattleStarted>());
            Assert.That(log.OfType<PartyMoved>(), Is.Empty);
        }

        [Test]
        public void Ready_AfterBossWins_StartsNextRoundWithLevelUpsAndCards()
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var session = new GameSession(new SeededRandom(seed), CharacterClass.Barbarian);
                var log = session.Ready();
                var ended = log.OfType<RoundEnded>().Single();
                if (ended.Outcome == RoundOutcome.HeroesWonBattle)
                {
                    continue;
                }

                Assert.That(session.Round, Is.EqualTo(2));
                Assert.That(session.Boss.Level, Is.EqualTo(GameSession.BossStartLevel + 1));
                Assert.That(session.Boss.CurrentHp, Is.EqualTo(session.Boss.MaxHp));
                Assert.That(session.Party.Members.All(h => h.Level == 2), Is.True);
                Assert.That(session.Hand.Traps.Count, Is.EqualTo(5));
                Assert.That(log.Last(), Is.TypeOf<RoundStarted>());
                return;
            }

            Assert.Fail("Boss never won in 50 seeds.");
        }

        [Test]
        public void SingleUseTraps_TriggerOnEntry_AndAreSpentAfterUse()
        {
            var triggeredSomewhere = false;
            for (var seed = 0; seed < 30; seed++)
            {
                var session = new GameSession(new SeededRandom(seed), null, new Rules.BalanceSettings { SingleUseTraps = true });
                BuildDungeonWithTraps(session);
                var armed = new HashSet<HexCoord>(session.Map.Cells.Where(c => c.HasTrap).Select(c => c.Coord));

                var log = session.Ready();

                for (var i = 0; i < log.Count; i++)
                {
                    if (log[i] is PartyMoved moved && armed.Contains(moved.To))
                    {
                        Assert.That(log[i + 1], Is.TypeOf<TrapTriggered>(), $"seed {seed}");
                        triggeredSomewhere = true;
                    }

                    if (log[i] is TrapTriggered triggered && !triggered.Result.Saved)
                    {
                        Assert.That(triggered.Result.Damage, Is.GreaterThan(0));
                    }

                    if (log[i] is TrapSpent spent)
                    {
                        Assert.That(armed.Remove(spent.At), Is.True, $"seed {seed}: trap spent twice or never armed");
                        Assert.That(session.Map.TryGetCell(spent.At, out var cell) && cell.HasTrap, Is.False);
                    }
                }
            }

            Assert.That(triggeredSomewhere, Is.True);
        }

        [Test]
        public void BossLeveledUp_ReportsNewMaxHp()
        {
            for (var seed = 0; seed < 20; seed++)
            {
                var session = new GameSession(new SeededRandom(seed));
                var log = session.Ready();
                var leveled = log.OfType<BossLeveledUp>().SingleOrDefault();
                if (leveled != null)
                {
                    Assert.That(leveled.NewLevel, Is.EqualTo(session.Boss.Level));
                    Assert.That(leveled.MaxHp, Is.EqualTo(session.Boss.MaxHp));
                    return;
                }
            }

            Assert.Fail("Boss never leveled up in 20 seeds.");
        }

        [Test]
        public void PartySize_GrowsWithRound_UpToFour()
        {
            var maxRound = 0;
            for (var seed = 0; seed < 200; seed++)
            {
                var session = new GameSession(new SeededRandom(seed));
                while (session.Phase == GamePhase.Building && session.Round <= 6)
                {
                    Assert.That(session.Party.Members.Count, Is.EqualTo(Math.Min(session.Round, 4)), $"seed {seed}, round {session.Round}");
                    BuildDungeonWithTraps(session);
                    var started = session.Ready().OfType<RoundStarted>().SingleOrDefault();
                    if (started != null)
                    {
                        Assert.That(started.Party.Members.Count, Is.EqualTo(Math.Min(started.Round, 4)), $"seed {seed}");
                    }

                    maxRound = Math.Max(maxRound, session.Round);
                }
            }

            Assert.That(maxRound, Is.GreaterThanOrEqualTo(5), "no seed reached round 5 (party of 4 twice)");
        }

        [Test]
        public void DefaultTraps_AreReusable_TriggerOnEveryEntryAndNextRound()
        {
            var triggeredTwice = false;
            for (var seed = 0; seed < 30; seed++)
            {
                var session = new GameSession(new SeededRandom(seed));
                BuildDungeonWithTraps(session);
                var armed = new HashSet<HexCoord>(session.Map.Cells.Where(c => c.HasTrap).Select(c => c.Coord));
                Assert.That(armed, Is.Not.Empty, $"seed {seed}");

                for (var round = 0; round < 2 && session.Phase == GamePhase.Building; round++)
                {
                    var log = session.Ready();
                    Assert.That(log.OfType<TrapSpent>(), Is.Empty, $"seed {seed}");
                    var entries = 0;
                    for (var i = 0; i < log.Count; i++)
                    {
                        if (log[i] is PartyMoved moved && armed.Contains(moved.To))
                        {
                            Assert.That(log[i + 1], Is.TypeOf<TrapTriggered>(), $"seed {seed}, round {round}");
                            entries++;
                        }
                    }

                    triggeredTwice |= entries >= 2 || (round == 1 && entries >= 1);
                    Assert.That(session.Map.Cells.Where(c => c.HasTrap).Select(c => c.Coord), Is.EquivalentTo(armed));
                }
            }

            Assert.That(triggeredTwice, Is.True, "a trap never fired more than once");
        }

        [Test]
        public void DesignDocLiteralBalance_KeepsTrapsArmed()
        {
            var session = new GameSession(new SeededRandom(3), null, Rules.BalanceSettings.DesignDocLiteral());
            BuildDungeonWithTraps(session);
            var armed = session.Map.Cells.Count(c => c.HasTrap);
            var log = session.Ready();
            Assert.That(log.OfType<TrapSpent>(), Is.Empty);
            Assert.That(session.Map.Cells.Count(c => c.HasTrap), Is.EqualTo(armed));
        }

        [Test]
        public void EventLog_IsWellFormed_OverManyRounds()
        {
            for (var seed = 0; seed < 20; seed++)
            {
                var session = new GameSession(new SeededRandom(seed));
                for (var round = 0; round < 30 && session.Phase == GamePhase.Building; round++)
                {
                    BuildDungeonWithTraps(session);
                    var log = session.Ready();

                    Assert.That(log[0], Is.TypeOf<PartySpawned>());
                    Assert.That(log.OfType<RoundEnded>().Count(), Is.EqualTo(1));
                    var position = ((PartySpawned)log[0]).At;
                    foreach (var moved in log.OfType<PartyMoved>())
                    {
                        Assert.That(moved.From, Is.EqualTo(position));
                        var direction = moved.From.DirectionTo(moved.To);
                        Assert.That(direction.HasValue && session.Map.IsConnected(moved.From, direction.Value), Is.True);
                        position = moved.To;
                    }

                    if (session.Phase == GamePhase.GameOver)
                    {
                        Assert.That(log.Last(), Is.TypeOf<GameOver>());
                        Assert.That(log.OfType<RoundEnded>().Single().Outcome, Is.EqualTo(RoundOutcome.HeroesWonBattle));
                        Assert.Throws<InvalidOperationException>(() => session.Ready());
                        Assert.That(session.PlacePassage(0, HexCoord.Zero).Error, Is.EqualTo(CommandError.WrongPhase));
                    }
                    else
                    {
                        Assert.That(log.Last(), Is.TypeOf<RoundStarted>());
                    }
                }
            }
        }

        private static HexCoord PlaceAnyPassage(GameSession session)
        {
            foreach (var card in session.Hand.Passages.ToList())
            {
                var positions = session.Map.GetValidPassagePositions(card.Exits);
                if (positions.Count > 0)
                {
                    Assert.That(session.PlacePassage(card.Id, positions[0]).Success, Is.True);
                    return positions[0];
                }
            }

            throw new InvalidOperationException("No passage could be placed.");
        }

        /// <summary>Размещает все проходы как можно дальше от логова, затем все ловушки.</summary>
        private static void BuildDungeonWithTraps(GameSession session)
        {
            foreach (var card in session.Hand.Passages.ToList())
            {
                var positions = session.Map.GetValidPassagePositions(card.Exits);
                if (positions.Count > 0)
                {
                    var farthest = positions.OrderByDescending(p => p.DistanceTo(HexCoord.Zero)).First();
                    session.PlacePassage(card.Id, farthest);
                }
            }

            foreach (var trap in session.Hand.Traps.ToList())
            {
                var target = session.Map.Cells.FirstOrDefault(c => session.Map.CanPlaceTrap(c.Coord) == PlacementError.None);
                if (target != null)
                {
                    session.PlaceTrap(trap.Id, target.Coord);
                }
            }
        }
    }
}
