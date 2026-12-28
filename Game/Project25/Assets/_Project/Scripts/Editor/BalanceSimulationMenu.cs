using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.Core;
using Game.Core.Simulation;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Plays many automated matches and writes a balance report to Logs/dev-sim.txt.</summary>
    public static class BalanceSimulationMenu
    {
        private const string FilePath = "Logs/dev-sim.txt";
        private const int MatchesPerSetup = 1000;
        private const int RollLimit = 50000;

        [MenuItem("Project/Run Balance Simulation")]
        public static void Run()
        {
            var config = RulesetConfig.ClassicV1();
            var sb = new StringBuilder();
            sb.AppendLine("Balance simulation, ruleset " + config.Id + " v" + config.Version + ", " + MatchesPerSetup + " matches per row, " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine("A 'turn' is one player's go including extra rolls. Stalled = no winner after " + RollLimit + " rolls.");
            sb.AppendLine();

            foreach (var policy in new IActionPolicy[] { new GreedyPolicy(), new RandomPolicy() })
            {
                for (int players = 2; players <= 4; players++)
                {
                    sb.AppendLine(Report(config, players, policy));
                }
            }

            sb.AppendLine("Help for a stuck player: chance of a six while nothing else could move (17 = plain die)");
            foreach (int percent in new[] { 0, 25, 33, 40, 50 })
            {
                foreach (int players in new[] { 2, 4 })
                {
                    var option = RulesetConfig.ClassicV1();
                    option.StuckSixChancePercent = percent;
                    sb.AppendLine(StuckRow(option, players, percent));
                }
            }
            sb.AppendLine();

            sb.AppendLine("Playing on for every place (Normal bots, " + MatchesPerSetup + " matches): rolls when the first player finishes -> rolls when only the loser is left");
            foreach (int pawns in new[] { 4, 2 })
            {
                foreach (int players in new[] { 3, 4 })
                {
                    var ranked = RulesetConfig.ClassicV1();
                    ranked.PlayToLastPlace = true;
                    ranked.PawnsPerPlayer = pawns;
                    var first = new List<int>(); var all = new List<int>();
                    for (int i = 0; i < MatchesPerSetup; i++)
                    {
                        var r = MatchSimulator.Play(ranked, players, (ulong)(7000 + i), new GreedyPolicy(), RollLimit);
                        if (r.Stalled) continue;
                        first.Add(r.RollsAtFirstFinish); all.Add(r.MovementRolls);
                    }
                    first.Sort(); all.Sort();
                    sb.AppendLine("  " + players + " players, " + pawns + " pawns each: median " + first[first.Count / 2] + " -> " + all[all.Count / 2] + " (finished " + all.Count + ")");
                }
            }
            sb.AppendLine();

            sb.AppendLine("Special tiles (Hard bots, " + MatchesPerSetup + " matches per row)");
            foreach (int players in new[] { 2, 4 })
            {
                foreach (int tiles in new[] { 0, 3, 5, 7 })
                {
                    var policies = new IActionPolicy[players];
                    for (int i = 0; i < players; i++) policies[i] = new TacticalPolicy();
                    var turns = new List<int>();
                    long effects = 0, leads = 0, captures = 0; int n = 0; var wins = new int[players];
                    for (int i = 0; i < MatchesPerSetup; i++)
                    {
                        var r = MatchSimulator.Play(config, (ulong)(3000 + i), policies, RollLimit, tiles);
                        if (r.Stalled) continue;
                        n++; turns.Add(r.Turns); effects += r.TileEffects; leads += r.LeadChanges; captures += r.Captures; wins[r.Winner]++;
                    }
                    turns.Sort();
                    int best = 0, worst = int.MaxValue;
                    foreach (int w in wins) { if (w > best) best = w; if (w < worst) worst = w; }
                    sb.AppendLine("  " + players + "p, " + tiles + " tiles: finished=" + n + " median turns=" + turns[n / 2] + " tile effects=" + Avg(effects, n)
                        + " lead changes=" + Avg(leads, n) + " captures=" + Avg(captures, n)
                        + " seat wins " + (100.0 * worst / n).ToString("0.0") + "-" + (100.0 * best / n).ToString("0.0") + "%");
                }
            }
            sb.AppendLine("  Hard vs Normal with 5 tiles: " + LadderTiles(config, new TacticalPolicy(), new GreedyPolicy(), 5));
            sb.AppendLine();

            sb.AppendLine("Bot ladder, 2 players, " + (LadderMatches * 2) + " matches per pairing (each side starts half of them)");
            sb.AppendLine(Ladder(config, "Hard vs Normal", new TacticalPolicy(), new GreedyPolicy()));
            sb.AppendLine(Ladder(config, "Normal vs Easy", new GreedyPolicy(), new CasualPolicy()));
            sb.AppendLine(Ladder(config, "Hard vs Easy", new TacticalPolicy(), new CasualPolicy()));
            sb.AppendLine(Ladder(config, "Easy vs Random", new CasualPolicy(), new RandomPolicy()));
            sb.AppendLine();
            sb.AppendLine("What each part of the Hard bot is worth, against Normal");
            sb.AppendLine(Ladder(config, "without the capture-risk estimate", new TacticalPolicy { RiskWeight = 0.0 }, new GreedyPolicy()));
            sb.AppendLine(Ladder(config, "without the tower-blocking bonus", new TacticalPolicy { BlockWeight = 0.0 }, new GreedyPolicy()));
            sb.AppendLine(Ladder(config, "without the deploy bonus", new TacticalPolicy { DeployBonus = 0.0 }, new GreedyPolicy()));
            sb.AppendLine();
            sb.AppendLine("One Hard bot among three Normal bots, 4 players, seat rotated: Hard wins "
                + OneAmongThree(config, new TacticalPolicy(), new GreedyPolicy()) + " (25.0% would be no advantage)");

            Directory.CreateDirectory("Logs");
            File.WriteAllText(FilePath, sb.ToString());
            Debug.Log("[Simulation] Report written to " + FilePath);
        }

        private static string Report(RulesetConfig config, int players, IActionPolicy policy)
        {
            var rolls = new List<int>(MatchesPerSetup);
            var turns = new List<int>(MatchesPerSetup);
            var wins = new int[players];
            long captures = 0, duels = 0, duelsWon = 0, waits = 0, jumps = 0, forfeits = 0, towers = 0;
            int stalled = 0;

            for (int i = 0; i < MatchesPerSetup; i++)
            {
                var r = MatchSimulator.Play(config, players, (ulong)(1000 + i), policy, RollLimit);
                if (r.Stalled) { stalled++; continue; }
                rolls.Add(r.MovementRolls);
                turns.Add(r.Turns);
                wins[r.Winner]++;
                captures += r.Captures; duels += r.Duels; duelsWon += r.DuelsWon;
                waits += r.GateWaits; jumps += r.GateJumps; forfeits += r.ForfeitedRolls; towers += r.TowersFormed;
            }

            var sb = new StringBuilder();
            sb.AppendLine(policy.GetType().Name + ", " + players + " players");
            int done = rolls.Count;
            sb.AppendLine("  finished=" + done + " stalled=" + stalled);
            if (done == 0) return sb.ToString();

            rolls.Sort();
            turns.Sort();
            sb.AppendLine("  turns per match: median=" + turns[done / 2] + " p10=" + turns[done / 10] + " p90=" + turns[done * 9 / 10] + " max=" + turns[done - 1]);
            sb.AppendLine("  rolls per match: median=" + rolls[done / 2] + " p90=" + rolls[done * 9 / 10]);
            sb.AppendLine("  per match: captures=" + Avg(captures, done) + " towers=" + Avg(towers, done) + " duels=" + Avg(duels, done)
                + " forfeited rolls=" + Avg(forfeits, done) + " gate waits=" + Avg(waits, done) + " gate jumps=" + Avg(jumps, done));
            sb.AppendLine("  duel win rate=" + (duels == 0 ? "n/a" : (100.0 * duelsWon / duels).ToString("0.0") + "%"));
            var seat = new StringBuilder("  wins by seat:");
            for (int p = 0; p < players; p++) seat.Append(" P" + (p + 1) + "=" + (100.0 * wins[p] / done).ToString("0.0") + "%");
            sb.AppendLine(seat.ToString());
            return sb.ToString();
        }

        private const int LadderMatches = 2000;

        private static string StuckRow(RulesetConfig config, int players, int percent)
        {
            var turns = new List<int>();
            var idle = new List<int>();
            long rolls = 0, forfeits = 0, captures = 0;
            var wins = new int[players];
            for (int i = 0; i < MatchesPerSetup; i++)
            {
                var r = MatchSimulator.Play(config, players, (ulong)(1000 + i), new GreedyPolicy(), RollLimit);
                if (r.Stalled) continue;
                turns.Add(r.Turns); idle.Add(r.LongestIdleTurns);
                rolls += r.MovementRolls; forfeits += r.ForfeitedRolls; captures += r.Captures; wins[r.Winner]++;
            }
            turns.Sort(); idle.Sort();
            int n = turns.Count;
            int best = 0, worst = int.MaxValue;
            foreach (int w in wins) { if (w > best) best = w; if (w < worst) worst = w; }
            return "  " + percent + "% " + players + "p: median turns=" + turns[n / 2]
                + " wasted rolls=" + (100.0 * forfeits / rolls).ToString("0") + "%"
                + " longest wait in a match: median=" + idle[n / 2] + " p90=" + idle[n * 9 / 10] + " worst=" + idle[n - 1]
                + " captures=" + Avg(captures, n)
                + " seat wins " + (100.0 * worst / n).ToString("0.0") + "-" + (100.0 * best / n).ToString("0.0") + "%";
        }

        private static string Ladder(RulesetConfig config, string name, IActionPolicy a, IActionPolicy b)
        {
            int winsA = 0, done = 0;
            for (int i = 0; i < LadderMatches; i++)
            {
                ulong seed = (ulong)(50000 + i);
                var first = MatchSimulator.Play(config, seed, new[] { a, b }, RollLimit);
                if (!first.Stalled) { done++; if (first.Winner == 0) winsA++; }
                var second = MatchSimulator.Play(config, seed, new[] { b, a }, RollLimit);
                if (!second.Stalled) { done++; if (second.Winner == 1) winsA++; }
            }
            return "  " + name + ": first-named wins " + (100.0 * winsA / Math.Max(1, done)).ToString("0.0") + "% of " + done;
        }

        private static string LadderTiles(RulesetConfig config, IActionPolicy a, IActionPolicy b, int tiles)
        {
            int winsA = 0, done = 0;
            for (int i = 0; i < LadderMatches; i++)
            {
                ulong seed = (ulong)(50000 + i);
                var first = MatchSimulator.Play(config, seed, new[] { a, b }, RollLimit, tiles);
                if (!first.Stalled) { done++; if (first.Winner == 0) winsA++; }
                var second = MatchSimulator.Play(config, seed, new[] { b, a }, RollLimit, tiles);
                if (!second.Stalled) { done++; if (second.Winner == 1) winsA++; }
            }
            return "first-named wins " + (100.0 * winsA / Math.Max(1, done)).ToString("0.0") + "% of " + done;
        }

        private static string OneAmongThree(RulesetConfig config, IActionPolicy special, IActionPolicy others)
        {
            int wins = 0, done = 0;
            for (int i = 0; i < 2000; i++)
            {
                int seat = i % 4;
                var policies = new[] { others, others, others, others };
                policies[seat] = special;
                var r = MatchSimulator.Play(config, (ulong)(90000 + i), policies, RollLimit);
                if (r.Stalled) continue;
                done++;
                if (r.Winner == seat) wins++;
            }
            return (100.0 * wins / Math.Max(1, done)).ToString("0.0") + "% of " + done;
        }

        private static string Avg(long total, int matches)
        {
            return ((double)total / matches).ToString("0.0");
        }
    }
}
