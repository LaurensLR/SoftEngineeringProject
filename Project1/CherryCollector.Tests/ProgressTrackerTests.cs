using CherryCollector.Systems;
using CherryCollector.Systems.Events;
using CherryCollector.Systems.Save;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    /// <summary>ProgressTracker turns events into save changes. Always on an in-memory store.</summary>
    public class ProgressTrackerTests
    {
        private readonly GameEvents _events = new GameEvents();
        private readonly GameSettings _settings = new GameSettings();
        private readonly GameStats _stats;
        private readonly InMemorySaveStore _store;
        private readonly ProgressTracker _tracker;

        public ProgressTrackerTests(SaveData initial = null)
        {
            _stats = new GameStats(_events);
            _store = new InMemorySaveStore(initial);
            _tracker = new ProgressTracker(_events, _store, _settings, _stats);
        }

        private void PlayLevel(int level, float seconds, int goldenFound = 0, int goldenTotal = 1)
        {
            _events.Publish(new LevelStarted(level, goldenTotal));
            _stats.Tick(seconds);
            for (int i = 0; i < goldenFound; i++) _events.Publish(new GoldenCherryCollected(Vector2.Zero));
            _events.Publish(new LevelCompleted(level));
        }

        [Fact]
        public void LevelCompleted_RecordsTheTime_UnlocksTheNextLevel_AndSaves()
        {
            PlayLevel(1, 12.5f, goldenFound: 1);

            var saved = _store.Load();
            Assert.Equal(12.5f, saved.BestTimes[1]);
            Assert.Equal(2, saved.UnlockedLevels);
            Assert.Equal(1, saved.GoldenCherries[1]);
        }

        [Fact]
        public void LevelCompleted_FirstTimeAndFasterTimeAreNewBests_SlowerIsNot()
        {
            PlayLevel(1, 20f);
            Assert.True(_tracker.IsNewBest(1));

            _events.Publish(new GameStarted());
            Assert.False(_tracker.IsNewBest(1)); // tags belong to one game

            PlayLevel(1, 25f); // stats cleared by GameStarted, so this is a slower run
            Assert.False(_tracker.IsNewBest(1));
            Assert.Equal(20f, _tracker.Data.BestTimes[1]);

            _events.Publish(new GameStarted());
            PlayLevel(1, 15f);
            Assert.True(_tracker.IsNewBest(1));
            Assert.Equal(15f, _tracker.Data.BestTimes[1]);
        }

        [Fact]
        public void LevelCompleted_InHardcore_RecordsAHardcoreTime_AndLeavesTheNormalOneAlone()
        {
            PlayLevel(1, 30f);
            _events.Publish(new GameStarted());
            _settings.Hardcore = true;

            PlayLevel(1, 50f);

            Assert.Equal(30f, _tracker.Data.BestTimes[1]);
            Assert.Equal(50f, _tracker.Data.HardcoreBestTimes[1]);
            Assert.True(_tracker.IsNewBest(1)); // first hardcore time
        }

        [Fact]
        public void LevelCompleted_KeepsTheHigherGoldenCherryCount()
        {
            PlayLevel(1, 10f, goldenFound: 2, goldenTotal: 2);
            _events.Publish(new GameStarted());
            PlayLevel(1, 10f, goldenFound: 1, goldenTotal: 2);

            Assert.Equal(2, _tracker.Data.GoldenCherries[1]);
        }

        [Fact]
        public void Constructor_AppliesSavedSettings()
        {
            var initial = new SaveData();
            initial.Settings.MusicVolume = 0.1f;
            initial.Settings.Muted = true;
            initial.Settings.ShowTimer = false;
            initial.Settings.Fullscreen = false;
            var settings = new GameSettings();

            new ProgressTracker(new GameEvents(), new InMemorySaveStore(initial), settings, _stats);

            Assert.Equal(0.1f, settings.MusicVolume);
            Assert.True(settings.Muted);
            Assert.False(settings.ShowTimer);
            Assert.False(settings.Fullscreen);
        }

        [Fact]
        public void SaveSettings_WritesTheCurrentSettings()
        {
            _settings.SfxVolume = 0.3f;
            _settings.ReduceMotion = true;

            _tracker.SaveSettings();

            var saved = _store.Load();
            Assert.Equal(0.3f, saved.Settings.SfxVolume);
            Assert.True(saved.Settings.ReduceMotion);
        }

        [Fact]
        public void GoldenCherryCollected_AloneDoesNotWriteTheSave()
        {
            _events.Publish(new LevelStarted(1, 1));
            _events.Publish(new GoldenCherryCollected(Vector2.Zero));

            Assert.Equal(0, _store.SaveCount); // only a finished level counts
        }
    }
}
