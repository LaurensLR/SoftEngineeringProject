using System.Collections.Generic;
using System.Linq;

namespace CherryCollector.Systems.Events
{
    /// <summary>What happened on one level during the current game.</summary>
    public class LevelStats
    {
        public int Cherries { get; internal set; }

        /// <summary>Golden cherries taken in this level (optional, not needed for the door).</summary>
        public int GoldenCherries { get; internal set; }

        /// <summary>Golden cherries this level holds.</summary>
        public int GoldenCherriesTotal { get; internal set; }
        public int Hits { get; internal set; }
        public int Deaths { get; internal set; }
        public float Seconds { get; internal set; }
    }

    /// <summary>
    ///   GameStats CLASS - COUNTS WHAT THE PLAYER DOES
    ///   PURPOSE:
    ///   Deaths, hits taken, cherries, golden cherries and play time per level for the current game. It only
    ///   listens to the event bus (cherries, golden cherries, hero hurt and died, level started, game started)
    ///   plus one Tick call for time, so no game object knows it exists. The win screen and
    ///   save file of later sprints read from it.
    ///   DESIGN PATTERNS APPLIED:
    ///   [OBSERVER] A subscriber of IEventBus.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only counts; it never changes the game.
    ///   A new game clears everything. Starting a level again (retry) keeps its deaths, hits
    ///   and time, but clears its cherries because they come back.
    /// </summary>
    public class GameStats
    {
        private readonly Dictionary<int, LevelStats> _levels = new();
        private LevelStats _current;

        public GameStats(IEventBus events)
        {
            events.Subscribe<GameStarted>(_ => Clear());
            events.Subscribe<LevelStarted>(OnLevelStarted);
            events.Subscribe<CherryCollected>(_ => { if (_current != null) _current.Cherries++; });
            events.Subscribe<GoldenCherryCollected>(_ => { if (_current != null) _current.GoldenCherries++; });
            events.Subscribe<HeroHurt>(_ => { if (_current != null) _current.Hits++; });
            events.Subscribe<HeroDied>(_ => { if (_current != null) _current.Deaths++; });
        }

        /// <summary>Stats per level number, for the levels started so far.</summary>
        public IReadOnlyDictionary<int, LevelStats> Levels => _levels;

        public int TotalDeaths => _levels.Values.Sum(l => l.Deaths);
        public int TotalHits => _levels.Values.Sum(l => l.Hits);
        public int TotalCherries => _levels.Values.Sum(l => l.Cherries);
        public int TotalGoldenCherries => _levels.Values.Sum(l => l.GoldenCherries);
        public int TotalGoldenCherriesAvailable => _levels.Values.Sum(l => l.GoldenCherriesTotal);
        public float TotalSeconds => _levels.Values.Sum(l => l.Seconds);

        /// <summary>Adds play time to the current level. Called every frame the game is being played.</summary>
        public void Tick(float seconds)
        {
            if (_current != null) _current.Seconds += seconds;
        }

        private void Clear()
        {
            _levels.Clear();
            _current = null;
        }

        private void OnLevelStarted(LevelStarted evt)
        {
            if (!_levels.TryGetValue(evt.LevelNumber, out _current))
            {
                _current = new LevelStats();
                _levels[evt.LevelNumber] = _current;
            }
            _current.Cherries = 0;
            _current.GoldenCherries = 0; // a restart finds the golden cherries again
            _current.GoldenCherriesTotal = evt.GoldenCherries;
        }
    }
}
