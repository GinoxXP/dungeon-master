using System;
using System.Collections.Generic;
using System.Linq;
using DungeonMaster.Core.Hex;
using DungeonMaster.Core.Random;
using DungeonMaster.Game.Dungeon;
using DungeonMaster.Game.Events;
using DungeonMaster.Game.Rules;
using DungeonMaster.Game.Session;

namespace DungeonMaster.Balance
{
    /// <summary>
    /// Симулирует партии двумя стратегиями игрока и печатает доли побед босса.
    /// Цель баланса: без ловушек босс проигрывает, с ловушками — выживает несколько раундов.
    /// </summary>
    public static class Program
    {
        private const int MaxRounds = 30;

        public static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "grid")
            {
                Grid(args.Length > 1 ? int.Parse(args[1]) : 400);
                return;
            }

            var games = args.Length > 0 ? int.Parse(args[0]) : 2000;
            var settings = new BalanceSettings();
            Console.WriteLine("Параметры: " + settings);
            Print("Без ловушек", Simulate(settings, games, placeTraps: false));
            Print("С ловушками", Simulate(settings, games, placeTraps: true));
        }

        private static void Grid(int games)
        {
            var parties = new[] { new[] { 5, 20, 35, 40 }, new[] { 0, 15, 35, 50 } };
            Console.WriteLine("settings | noTraps: win1 avg | traps: win1 win3 win5 win10 median avg | trapDmg");
            foreach (var party in parties)
            foreach (var multiplier in new[] { 3, 4, 5 })
            foreach (var step in new[] { 2, 3, 4 })
            foreach (var half in new[] { false, true })
            {
                var settings = new BalanceSettings
                {
                    PartySizeGrowsWithRound = false,
                    PartySizeWeights = party,
                    TrapDiceMultiplier = multiplier,
                    TrapDiceLevelStep = step,
                    HalfDamageOnSave = half,
                };
                var none = Simulate(settings, games, false);
                var traps = Simulate(settings, games, true);
                Console.WriteLine($"{settings} | {none.Win(1)} {none.Average:F2} | {traps.Win(1)} {traps.Win(3)} {traps.Win(5)} {traps.Win(10)} {traps.Median} {traps.Average:F2} | {traps.TrapDamage:F2}");
            }
        }

        private sealed class Stats
        {
            public int[] Survived;
            public double TrapDamage;

            public double Average => Survived.Average();

            public int Median => Survived[Survived.Length / 2];

            public string Win(int rounds) => Percent(Survived.Count(s => s >= rounds), Survived.Length);
        }

        private static Stats Simulate(BalanceSettings settings, int games, bool placeTraps)
        {
            var survived = new int[games];
            var trapDamage = 0L;
            var trapEntries = 0L;
            for (var seed = 0; seed < games; seed++)
            {
                var session = new GameSession(new SeededRandom(seed), null, settings);
                while (session.Phase == GamePhase.Building && session.Round <= MaxRounds)
                {
                    Build(session, placeTraps);
                    foreach (var e in session.Ready().OfType<TrapTriggered>())
                    {
                        trapDamage += e.Result.Damage;
                        trapEntries++;
                    }
                }

                survived[seed] = session.RoundsSurvived;
            }

            Array.Sort(survived);
            return new Stats { Survived = survived, TrapDamage = trapEntries == 0 ? 0 : (double)trapDamage / trapEntries };
        }

        private static void Print(string title, Stats stats)
        {
            Console.WriteLine($"== {title} ({stats.Survived.Length} партий)");
            Console.WriteLine($"   победа в 1-м раунде: {stats.Win(1)}");
            Console.WriteLine($"   дожил до 3-го раунда: {stats.Win(3)}, до 5-го: {stats.Win(5)}, до 10-го: {stats.Win(10)}");
            Console.WriteLine($"   раундов отбито: среднее {stats.Average:F2}, медиана {stats.Median}, макс {stats.Survived[stats.Survived.Length - 1]}");
            if (stats.TrapDamage > 0)
            {
                Console.WriteLine($"   средний урон ловушки по герою: {stats.TrapDamage:F2}");
            }
        }

        private static string Percent(int count, int total) => $"{100.0 * count / total:F1}%";

        /// <summary>Простая стратегия: проходы как можно дальше от логова, ловушки на клетки кратчайшего пути.</summary>
        private static void Build(GameSession session, bool placeTraps)
        {
            foreach (var card in session.Hand.Passages.ToList())
            {
                HexCoord? best = null;
                var bestScore = int.MinValue;
                var bestRotation = 0;
                for (var rotation = 0; rotation < 6; rotation++)
                {
                    foreach (var position in session.Map.GetValidPassagePositions(card.Exits))
                    {
                        // Дальше от логова и меньше ответвлений — длиннее путь героев.
                        var score = position.DistanceTo(HexCoord.Zero) * 10 - card.Exits.Count;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = position;
                            bestRotation = rotation;
                        }
                    }

                    session.RotatePassage(card.Id, 1);
                }

                if (best.HasValue)
                {
                    session.RotatePassage(card.Id, bestRotation);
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
                    .OrderBy(c => distances.TryGetValue(c.Coord, out var d) ? d : int.MaxValue)
                    .FirstOrDefault();
                if (target == null)
                {
                    break;
                }

                session.PlaceTrap(trap.Id, target.Coord);
            }
        }
    }
}
