using System.Collections.Generic;
using CherryCollector.Systems.Events;
using CherryCollector.Systems.Input;

namespace CherryCollector.Systems.Save
{
    /// <summary>
    ///   ProgressTracker CLASS - KEEPS THE SAVE UP TO DATE
    ///   PURPOSE:
    ///   Loads the save at start-up (and applies its settings to GameSettings and its key bindings to InputBindings), then listens to
    ///   the event bus: when a level is completed it records the time of that level (from
    ///   GameStats) as a normal or hardcore best, the golden cherries found, and unlocks the next
    ///   level, then saves. The level select screen reads Data; the win screen asks IsNewBest.
    ///   DESIGN PATTERNS APPLIED:
    ///   [OBSERVER] Subscribes to GameStarted and LevelCompleted; no game object knows it exists.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Turns events into save changes; the file format is the store's business.
    ///   [D] Gets its ISaveStore injected (in-memory in tests and capture mode).
    ///   NEW BEST:
    ///   A time is a new best when it beats the saved best of the same mode, or when the level
    ///   had no time yet. The tags are kept for the current game only (a new game clears them),
    ///   because by the time the win screen shows, the saved best has already been replaced.
    /// </summary>
    public class ProgressTracker
    {
        private readonly ISaveStore _store;
        private readonly GameSettings _settings;
        private readonly GameStats _stats;
        private readonly InputBindings _bindings;
        private readonly HashSet<int> _newBests = new();

        /// <param name="bindings">The key bindings to load from and save to the file; null = not kept (tests).</param>
        public ProgressTracker(IEventBus events, ISaveStore store, GameSettings settings, GameStats stats,
            InputBindings bindings = null)
        {
            _store = store;
            _settings = settings;
            _stats = stats;
            _bindings = bindings;

            Data = _store.Load();
            Data.Settings.ApplyTo(_settings);
            _bindings?.ApplySaved(Data.Settings.KeyBindings);

            events.Subscribe<GameStarted>(_ => _newBests.Clear());
            events.Subscribe<LevelCompleted>(OnLevelCompleted);
        }

        /// <summary>What is saved: read by the level select screen. Changes only through events and SaveSettings.</summary>
        public SaveData Data { get; }

        /// <summary>True when the time of this game on the level beat the saved best (or was the first one).</summary>
        public bool IsNewBest(int levelNumber) => _newBests.Contains(levelNumber);

        /// <summary>Writes the current settings and key bindings (and everything else) to the store.</summary>
        public void SaveSettings() => Save();

        private void OnLevelCompleted(LevelCompleted completed)
        {
            int level = completed.LevelNumber;
            Data.UnlockAfter(level);

            if (_stats.Levels.TryGetValue(level, out var stats))
            {
                if (Data.RecordTime(level, stats.Seconds, _settings.Hardcore)) _newBests.Add(level);
                else _newBests.Remove(level);
                Data.RecordGoldenCherries(level, stats.GoldenCherries);
            }

            Save();
        }

        private void Save()
        {
            Data.Settings.CopyFrom(_settings);
            if (_bindings != null) Data.Settings.KeyBindings = _bindings.ToSaved();
            _store.Save(Data);
        }
    }
}
