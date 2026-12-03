using System.Collections.Generic;
using System.Linq;

namespace CherryCollector.Systems.Save
{
    /// <summary>
    ///   SaveData CLASS - EVERYTHING THAT SURVIVES A RESTART
    ///   PURPOSE:
    ///   Plain data that is written to save.json: how many levels are unlocked, the best time per
    ///   level (normal and hardcore), the golden cherries found per level and the settings.
    ///   Level numbers start at 1. Times are seconds.
    ///   RULES:
    ///     • Level 1 is always unlocked; finishing level n unlocks level n + 1
    ///     • A best time only ever gets lower; golden cherries only ever go up
    ///     • Normalize() repairs a loaded file (missing parts, impossible numbers)
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Holds data and the small rules about it; reading and writing files is ISaveStore's job.
    /// </summary>
    public class SaveData
    {
        /// <summary>Highest level number the player may start (finished levels + 1, at least 1).</summary>
        public int UnlockedLevels { get; set; } = 1;

        /// <summary>Best time per level number for a normal run.</summary>
        public Dictionary<int, float> BestTimes { get; set; } = new();

        /// <summary>Best time per level number for a hardcore (one life) run.</summary>
        public Dictionary<int, float> HardcoreBestTimes { get; set; } = new();

        /// <summary>Most golden cherries found in one run per level number.</summary>
        public Dictionary<int, int> GoldenCherries { get; set; } = new();

        /// <summary>Volumes, mute, fullscreen, reduce motion, show timer and key bindings.</summary>
        public SettingsData Settings { get; set; } = new();

        public bool IsUnlocked(int levelNumber) => levelNumber >= 1 && levelNumber <= UnlockedLevels;

        /// <summary>The saved best time of a level for normal or hardcore runs, or null when there is none.</summary>
        public float? BestTime(int levelNumber, bool hardcore)
        {
            var times = hardcore ? HardcoreBestTimes : BestTimes;
            return times.TryGetValue(levelNumber, out float seconds) ? seconds : null;
        }

        /// <summary>Golden cherries found on a level (0 when never found).</summary>
        public int GoldenCherriesFound(int levelNumber) =>
            GoldenCherries.TryGetValue(levelNumber, out int found) ? found : 0;

        /// <summary>
        /// Saves the time when it is the first one or beats the saved best.
        /// </summary>
        /// <returns>True when it is a new best (the first time on a level counts).</returns>
        public bool RecordTime(int levelNumber, float seconds, bool hardcore)
        {
            var times = hardcore ? HardcoreBestTimes : BestTimes;
            if (times.TryGetValue(levelNumber, out float best) && seconds >= best) return false;

            times[levelNumber] = seconds;
            return true;
        }

        /// <summary>Remembers the golden cherry count of a run when it is higher than the saved one.</summary>
        public void RecordGoldenCherries(int levelNumber, int found)
        {
            if (found > GoldenCherriesFound(levelNumber)) GoldenCherries[levelNumber] = found;
        }

        /// <summary>Makes sure the level after <paramref name="levelNumber"/> is unlocked.</summary>
        public void UnlockAfter(int levelNumber)
        {
            if (levelNumber + 1 > UnlockedLevels) UnlockedLevels = levelNumber + 1;
        }

        /// <summary>
        /// Repairs data that came from a file: parts that are missing become empty, and
        /// levels or times that make no sense are dropped.
        /// </summary>
        public void Normalize()
        {
            if (UnlockedLevels < 1) UnlockedLevels = 1;
            BestTimes = CleanTimes(BestTimes);
            HardcoreBestTimes = CleanTimes(HardcoreBestTimes);
            GoldenCherries = (GoldenCherries ?? new())
                .Where(pair => pair.Key >= 1 && pair.Value > 0)
                .ToDictionary(pair => pair.Key, pair => pair.Value);
            Settings ??= new SettingsData();
            Settings.Normalize();
        }

        private static Dictionary<int, float> CleanTimes(Dictionary<int, float> times) =>
            (times ?? new())
                .Where(pair => pair.Key >= 1 && pair.Value > 0f && float.IsFinite(pair.Value))
                .ToDictionary(pair => pair.Key, pair => pair.Value);
    }
}
