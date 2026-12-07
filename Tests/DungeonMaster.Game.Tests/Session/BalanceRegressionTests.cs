using System.Linq;
using DungeonMaster.Core.Hex;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Dungeon;
using DungeonMaster.Game.Session;
using NUnit.Framework;

namespace DungeonMaster.Game.Tests.Session
{
    /// <summary>
    /// Страхует подобранный профиль <see cref="Rules.BalanceSettings.Tuned"/> (docs/BALANCE.md): без ловушек босс проигрывает первый раунд,
    /// с ловушками на маршруте — обычно выигрывает. Подробный отчёт: Tests/DungeonMaster.Balance.
    /// </summary>
    [Category("Balance")]
    public class BalanceRegressionTests
    {
        private const int Games = 400;

        [Test]
        public void WithoutTraps_BossUsuallyLosesFirstRound()
        {
            Assert.That(FirstRoundWinRate(placeTraps: false), Is.LessThan(0.2));
        }

        [Test]
        public void WithTraps_BossUsuallyWinsFirstRound()
        {
            // Стратегия здесь проще, чем в симуляторе (без подбора поворота), поэтому порог ниже 82% из отчёта.
            Assert.That(FirstRoundWinRate(placeTraps: true), Is.GreaterThan(0.55));
        }

        private static double FirstRoundWinRate(bool placeTraps)
        {
            var wins = 0;
            for (var seed = 0; seed < Games; seed++)
            {
                var session = new GameSession(new SeededRandom(seed), null, Rules.BalanceSettings.Tuned());
                Build(session, placeTraps);
                session.Ready();
                if (session.Phase == GamePhase.Building)
                {
                    wins++;
                }
            }

            return (double)wins / Games;
        }

        private static void Build(GameSession session, bool placeTraps)
        {
            foreach (var card in session.Hand.Passages.ToList())
            {
                var best = session.Map.GetValidPassagePositions(card.Exits)
                    .OrderByDescending(p => p.DistanceTo(HexCoord.Zero))
                    .Cast<HexCoord?>()
                    .FirstOrDefault();
                if (best.HasValue)
                {
                    session.PlacePassage(card.Id, best.Value);
                }
            }

            if (!placeTraps)
            {
                return;
            }

            var distances = session.Map.ComputeDistancesToLair();
            foreach (var trap in session.Hand.Traps.ToList())
            {
                var target = session.Map.Cells
                    .Where(c => session.Map.CanPlaceTrap(c.Coord) == PlacementError.None)
                    .OrderBy(c => distances[c.Coord])
                    .FirstOrDefault();
                if (target != null)
                {
                    session.PlaceTrap(trap.Id, target.Coord);
                }
            }
        }
    }
}
