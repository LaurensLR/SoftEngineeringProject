using CherryCollector.Systems;
using CherryCollector.Systems.Save;

namespace CherryCollector.Tests
{
    /// <summary>SaveData rules, the JSON round trip and the two stores. Files only go to a temporary folder.</summary>
    public class SaveTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "CherryDungeonsTests_" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
        }

        private string SavePath => Path.Combine(_folder, "save.json");

        private static SaveData SampleData()
        {
            var data = new SaveData { UnlockedLevels = 4 };
            data.BestTimes[1] = 12.5f;
            data.BestTimes[3] = 40.25f;
            data.HardcoreBestTimes[1] = 20f;
            data.GoldenCherries[4] = 1;
            data.Settings.MusicVolume = 0.25f;
            data.Settings.SfxVolume = 0.6f;
            data.Settings.Muted = true;
            data.Settings.Fullscreen = false;
            data.Settings.ReduceMotion = true;
            data.Settings.ShowTimer = false;
            data.Settings.KeyBindings["Jump"] = "Space";
            return data;
        }

        private static void AssertSame(SaveData expected, SaveData actual)
        {
            Assert.Equal(expected.UnlockedLevels, actual.UnlockedLevels);
            Assert.Equal(expected.BestTimes, actual.BestTimes);
            Assert.Equal(expected.HardcoreBestTimes, actual.HardcoreBestTimes);
            Assert.Equal(expected.GoldenCherries, actual.GoldenCherries);
            Assert.Equal(expected.Settings.MusicVolume, actual.Settings.MusicVolume);
            Assert.Equal(expected.Settings.SfxVolume, actual.Settings.SfxVolume);
            Assert.Equal(expected.Settings.Muted, actual.Settings.Muted);
            Assert.Equal(expected.Settings.Fullscreen, actual.Settings.Fullscreen);
            Assert.Equal(expected.Settings.ReduceMotion, actual.Settings.ReduceMotion);
            Assert.Equal(expected.Settings.ShowTimer, actual.Settings.ShowTimer);
            Assert.Equal(expected.Settings.KeyBindings, actual.Settings.KeyBindings);
        }

        [Fact]
        public void FileStore_RoundTrip_GivesTheSameData()
        {
            var store = new FileSaveStore(SavePath);
            var data = SampleData();

            store.Save(data);
            var loaded = new FileSaveStore(SavePath).Load();

            AssertSame(data, loaded);
        }

        [Fact]
        public void FileStore_SaveCreatesTheFolder_AndLeavesNoTempFile()
        {
            new FileSaveStore(SavePath).Save(SampleData());
            new FileSaveStore(SavePath).Save(SampleData()); // second save replaces the first

            Assert.True(File.Exists(SavePath));
            Assert.False(File.Exists(SavePath + ".tmp"));
        }

        [Fact]
        public void FileStore_MissingFile_GivesDefaults()
        {
            var loaded = new FileSaveStore(SavePath).Load();

            Assert.Equal(1, loaded.UnlockedLevels);
            Assert.Empty(loaded.BestTimes);
            Assert.True(loaded.Settings.ShowTimer);
        }

        [Theory]
        [InlineData("this is not json {{{")]
        [InlineData("")]
        [InlineData("null")]
        [InlineData("{\"UnlockedLevels\": \"many\"}")]
        [InlineData("{\"UnlockedLevels\": 3, \"BestTimes\": {\"1\": 12.5")] // cut off half way
        [InlineData("{\"BestTimes\": {\"one\": 12.5}}")] // a level number that is not a number
        [InlineData("{\"UnlockedLevels\": 99999999999}")] // too big for an int
        [InlineData("[1, 2, 3]")]
        public void FileStore_CorruptFile_GivesDefaults_AndKeepsABackup(string content)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(SavePath, content);

            var loaded = new FileSaveStore(SavePath).Load();

            Assert.Equal(1, loaded.UnlockedLevels);
            Assert.Empty(loaded.BestTimes);
            Assert.Equal(content, File.ReadAllText(SavePath + ".bak"));
        }

        [Fact]
        public void FileStore_CorruptFile_IsReplacedByTheNextSave()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(SavePath, "garbage");
            var store = new FileSaveStore(SavePath);
            store.Load();

            store.Save(SampleData());

            Assert.Equal(4, new FileSaveStore(SavePath).Load().UnlockedLevels);
        }

        [Fact]
        public void FileStore_PartialFile_FillsTheMissingPartsWithDefaults()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(SavePath, "{\"UnlockedLevels\": 3, \"BestTimes\": null, \"Settings\": null}");

            var loaded = new FileSaveStore(SavePath).Load();

            Assert.Equal(3, loaded.UnlockedLevels);
            Assert.Empty(loaded.BestTimes);
            Assert.NotNull(loaded.Settings);
            Assert.Equal(GameSettings.DefaultMusicVolume, loaded.Settings.MusicVolume);
        }

        [Fact]
        public void Normalize_DropsImpossibleValues()
        {
            var data = new SaveData { UnlockedLevels = -5 };
            data.BestTimes[0] = 10f;      // no level 0
            data.BestTimes[2] = -3f;      // negative time
            data.BestTimes[3] = 8f;
            data.GoldenCherries[1] = 0;   // nothing found
            data.Settings.MusicVolume = 7f;

            data.Normalize();

            Assert.Equal(1, data.UnlockedLevels);
            Assert.Equal(new[] { 3 }, data.BestTimes.Keys);
            Assert.Empty(data.GoldenCherries);
            Assert.Equal(1f, data.Settings.MusicVolume);
        }

        [Fact]
        public void InMemoryStore_StartsEmpty_AndKeepsWhatWasSaved()
        {
            var store = new InMemorySaveStore();
            Assert.Equal(1, store.Load().UnlockedLevels);

            store.Save(SampleData());

            AssertSame(SampleData(), store.Load());
            Assert.Equal(1, store.SaveCount);
        }

        [Fact]
        public void InMemoryStore_HandsOutCopies()
        {
            var store = new InMemorySaveStore(SampleData());

            var first = store.Load();
            first.UnlockedLevels = 8;

            Assert.Equal(4, store.Load().UnlockedLevels);
        }

        [Fact]
        public void RecordTime_OnlyKeepsABetterTime_PerMode()
        {
            var data = new SaveData();

            Assert.True(data.RecordTime(1, 30f, hardcore: false));   // first time
            Assert.False(data.RecordTime(1, 35f, hardcore: false));  // slower
            Assert.True(data.RecordTime(1, 25f, hardcore: false));
            Assert.True(data.RecordTime(1, 50f, hardcore: true));    // hardcore has its own best

            Assert.Equal(25f, data.BestTime(1, hardcore: false));
            Assert.Equal(50f, data.BestTime(1, hardcore: true));
            Assert.Null(data.BestTime(2, hardcore: false));
        }

        [Fact]
        public void Unlock_LevelOneIsAlwaysOpen_AndFinishingALevelOpensTheNext()
        {
            var data = new SaveData();
            Assert.True(data.IsUnlocked(1));
            Assert.False(data.IsUnlocked(2));
            Assert.False(data.IsUnlocked(0));

            data.UnlockAfter(1);
            data.UnlockAfter(1);
            data.UnlockAfter(3); // replaying earlier levels never locks anything again
            data.UnlockAfter(2);

            Assert.Equal(4, data.UnlockedLevels);
        }
    }
}
