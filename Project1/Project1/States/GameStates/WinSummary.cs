using System.Collections.Generic;
using System.Linq;
using CherryCollector.Systems.Events;
using CherryCollector.Systems.Save;
using CherryCollector.UI;

namespace CherryCollector.States.GameStates
{
    /// <summary>One line of the win screen table, already as text.</summary>
    public readonly record struct WinRow(string Level, string Time, string Deaths, string Cherries, string Golden, bool NewBest);

    /// <summary>
    ///   WinSummary CLASS - THE NUMBERS OF THE WIN SCREEN TABLE
    ///   PURPOSE:
    ///   Turns GameStats (what happened this game) and ProgressTracker (which times are new bests)
    ///   into the rows the win screen draws: one row per level played with time, deaths, cherries
    ///   and golden cherries, then a total row. Kept apart from WinState so it can be unit tested
    ///   without a screen.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only calculates rows; WinState only draws them.
    /// </summary>
    public static class WinSummary
    {
        /// <summary>The rows in level order; the last one is the total (never marked as a new best).</summary>
        public static List<WinRow> Build(GameStats stats, ProgressTracker progress)
        {
            var rows = stats.Levels
                .OrderBy(pair => pair.Key)
                .Select(pair => new WinRow(
                    $"LEVEL {pair.Key}",
                    TimeFormat.Format(pair.Value.Seconds),
                    pair.Value.Deaths.ToString(),
                    pair.Value.Cherries.ToString(),
                    GoldenText(pair.Value.GoldenCherries, pair.Value.GoldenCherriesTotal),
                    progress.IsNewBest(pair.Key)))
                .ToList();

            rows.Add(new WinRow(
                "TOTAL",
                TimeFormat.Format(stats.TotalSeconds),
                stats.TotalDeaths.ToString(),
                stats.TotalCherries.ToString(),
                GoldenText(stats.TotalGoldenCherries, stats.TotalGoldenCherriesAvailable),
                false));
            return rows;
        }

        // "found/total", or a dash for a level without golden cherries
        private static string GoldenText(int found, int total) => total > 0 ? $"{found}/{total}" : "-";
    }
}
