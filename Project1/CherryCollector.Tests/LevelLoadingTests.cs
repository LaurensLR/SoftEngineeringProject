using CherryCollector.Core;
using CherryCollector.Entities.Enemies;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    public class LevelLoadingTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "cherry-levels-" + Guid.NewGuid());

        public LevelLoadingTests()
        {
            Directory.CreateDirectory(_dir);
        }

        public void Dispose()
        {
            Directory.Delete(_dir, true);
        }

        private void Write(string name, params string[] lines) => File.WriteAllLines(Path.Combine(_dir, name), lines);

        [Fact]
        public void FileRepository_SortsLevelsByNumber_NotByName()
        {
            Write("level10.txt", "ten");
            Write("level2.txt", "two");
            Write("level1.txt", "one");
            Write("notes.txt", "ignored");
            Write("level3.md", "ignored");

            var levels = new FileLevelRepository(_dir).GetLevels();

            Assert.Equal(new[] { "one", "two", "ten" }, levels.Select(l => l[0]));
        }

        [Fact]
        public void FileRepository_SkipsCommentLines_AndTrailingEmptyLines()
        {
            Write("level1.txt", "; title", "#.#", "...", "", "");

            var map = new FileLevelRepository(_dir).GetLevels().Single();

            Assert.Equal(new[] { "#.#", "..." }, map);
        }

        [Fact]
        public void FileRepository_WithoutLevelFiles_Throws()
        {
            Assert.Throws<FileNotFoundException>(() => new FileLevelRepository(_dir).GetLevels());
            Assert.Throws<DirectoryNotFoundException>(() => new FileLevelRepository(Path.Combine(_dir, "missing")).GetLevels());
        }

        [Fact]
        public void AddingALevelFile_AddsALevel_WithoutCodeChange()
        {
            Write("level1.txt", "P.D", "###");
            int before = new LevelManager(TestWorld.Factory(), new FileLevelRepository(_dir)).LevelCount;

            Write("level2.txt", "P.D", "###");

            Assert.Equal(1, before);
            Assert.Equal(2, new LevelManager(TestWorld.Factory(), new FileLevelRepository(_dir)).LevelCount);
        }

        [Fact]
        public void RealLevelFiles_AreCopiedToOutput_EachWithOneSpawnAndADoorAndCherries()
        {
            var maps = new FileLevelRepository().GetLevels();
            var manager = new LevelManager(TestWorld.Factory(), new FileLevelRepository());

            Assert.True(maps.Count >= 3);
            for (int i = 0; i < maps.Count; i++)
            {
                Assert.Equal(1, maps[i].Sum(row => row.Count(c => c == Level.SpawnChar)));
                Assert.NotEmpty(manager.CurrentLevelObjects.OfType<Door>());
                Assert.True(manager.CherriesTotal > 0);
                if (manager.HasMoreLevels()) manager.NextLevel();
            }
        }

        [Fact]
        public void LevelSize_ComesFromTheMap_AndRowsMayDiffer()
        {
            var manager = TestWorld.CreateLevelManager();

            Assert.Equal(50 * 16, manager.LevelWidth);
            Assert.Equal(4 * 16, manager.LevelHeight);

            manager.NextLevel();
            manager.NextLevel(); // TestLevels.Three: the longest row has 12 columns

            Assert.Equal(12 * 16, manager.LevelWidth);
            Assert.Equal(4 * 16, manager.LevelHeight);
        }

        [Fact]
        public void Factory_CreatesRegisteredObjects_AndIgnoresUnknownCharacters()
        {
            var factory = TestWorld.Factory();

            Assert.IsType<Tile>(factory.CreateObject('#', new Vector2(32, 48), null));
            Assert.IsType<Cherry>(factory.CreateObject('C', Vector2.Zero, null));
            Assert.Null(factory.CreateObject('?', Vector2.Zero, null));
            Assert.Null(factory.CreateObject('.', Vector2.Zero, null));
        }

        [Fact]
        public void Factory_NewTypeIsAddedByRegistering_AndSnailGetsTheWorld()
        {
            var factory = TestWorld.Factory();
            var level = TestWorld.EmptyLevel();
            IWorldQuery received = null;
            factory.Register('X', (position, world) =>
            {
                received = world;
                return new Spike(null, position);
            });

            var made = factory.CreateObject('X', new Vector2(5, 6), level);

            Assert.IsType<Spike>(made);
            Assert.Same(level, received);
            Assert.IsType<Snail>(factory.CreateObject('S', Vector2.Zero, level));
        }
    }
}
