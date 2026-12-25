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

        private static string Avg(long total, int matches)
        {
            return ((double)total / matches).ToString("0.0");
        }
    }
}
