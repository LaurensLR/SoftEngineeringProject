using CherryCollector.Entities.Enemies;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    public class LevelManagerTests
    {
        private static LevelManager Create()
        {
            var factory = new LevelObjectFactory(null, null, null, null, null, null);
            return new LevelManager(factory);
        }

        private static void Collect(LevelManager level, int count)
        {
            foreach (var cherry in level.CurrentLevelObjects.OfType<Cherry>().Take(count).ToList())
                cherry.OnCollision(new StubHero());
        }

        [Fact]
        public void NewManager_StartsAtLevelOne_WithAllLevelsCounted()
        {
            var level = Create();

            Assert.Equal(1, level.CurrentLevelNumber);
            Assert.Equal(LevelRepository.GetLevels().Count, level.LevelCount);
            Assert.True(level.HasMoreLevels());
        }

        [Fact]
        public void CherriesTotal_MatchesCherriesInTheLevel_AndNoneCollectedAtStart()
        {
            var level = Create();

            int cherriesInLevel = level.CurrentLevelObjects.OfType<Cherry>().Count();
            Assert.True(cherriesInLevel > 0);
            Assert.Equal(cherriesInLevel, level.CherriesTotal);
            Assert.Equal(0, level.CherriesCollected);
        }

        [Fact]
        public void CherriesCollected_CountsUp_AndTotalStaysAfterCherriesAreRemoved()
        {
            var level = Create();
            int total = level.CherriesTotal;

            Collect(level, 1);
            Assert.Equal(1, level.CherriesCollected);

            level.Update(TestWorld.Frame()); // removes the collected cherry from the level
            Assert.Equal(1, level.CherriesCollected);
            Assert.Equal(total, level.CherriesTotal);
        }

        [Fact]
        public void NextLevel_AdvancesNumber_AndRecountsCherries()
        {
            var level = Create();

            level.NextLevel();

            Assert.Equal(2, level.CurrentLevelNumber);
            Assert.Equal(level.CurrentLevelObjects.OfType<Cherry>().Count(), level.CherriesTotal);
            Assert.Equal(0, level.CherriesCollected);
        }

        [Fact]
        public void HasMoreLevels_IsFalseOnTheLastLevel()
        {
            var level = Create();

            for (int i = 1; i < level.LevelCount; i++) level.NextLevel();

            Assert.False(level.HasMoreLevels());
        }

        [Fact]
        public void ResetLevel_True_GoesBackToLevelOne_AndRestoresCherries()
        {
            var level = Create();
            int totalLevelOne = level.CherriesTotal;
            level.NextLevel();
            level.NextLevel();

            level.ResetLevel(true);

            Assert.Equal(1, level.CurrentLevelNumber);
            Assert.Equal(totalLevelOne, level.CherriesTotal);
            Assert.Equal(0, level.CherriesCollected);
        }

        [Fact]
        public void ResetLevel_False_KeepsCurrentLevel_ButRestoresCherries()
        {
            var level = Create();
            level.NextLevel();
            Collect(level, 1);
            level.Update(TestWorld.Frame());

            level.ResetLevel(false);

            Assert.Equal(2, level.CurrentLevelNumber);
            Assert.Equal(0, level.CherriesCollected);
        }

        [Fact]
        public void Update_RemovesDeadEnemies()
        {
            var level = TestWorld.EmptyLevel();
            var alive = new Snail(null, new Vector2(100, 100), level);
            var dead = new Snail(null, new Vector2(200, 100), level);
            level.CurrentLevelObjects.Add(alive);
            level.CurrentLevelObjects.Add(dead);

            dead.Kill();
            level.Update(TestWorld.Frame());

            Assert.Contains(alive, level.CurrentLevelObjects);
            Assert.DoesNotContain(dead, level.CurrentLevelObjects);
        }

        [Fact]
        public void CheckLevelCompletion_RequiresAllCherries()
        {
            var level = Create();
            var inDoor = HeroInside(level.CurrentLevelObjects.OfType<Door>().First());

            Assert.False(level.CheckLevelCompletion(inDoor));
            Assert.True(level.IsPlayerAtLockedDoor(inDoor));

            Collect(level, level.CherriesTotal);

            Assert.True(level.CheckLevelCompletion(inDoor));
            Assert.False(level.IsPlayerAtLockedDoor(inDoor));
        }

        [Fact]
        public void CheckLevelCompletion_IsFalseWhenPlayerIsNotAtTheDoor()
        {
            var level = Create();
            Collect(level, level.CherriesTotal);

            Assert.False(level.CheckLevelCompletion(new Rectangle(0, 0, 26, 28)));
        }

        [Fact]
        public void Doors_AreCheckedWithoutDependingOnUpdateOrder_AndMoreThanOneWorks()
        {
            var first = new Door(null, new Vector2(100, 200));
            var second = new Door(null, new Vector2(400, 200));
            var level = TestWorld.EmptyLevel(first, second); // no cherries: always unlocked

            // Updating the level (every object) between frames changes nothing
            level.Update(TestWorld.Frame());
            Assert.True(level.CheckLevelCompletion(HeroInside(second)));
            level.Update(TestWorld.Frame());
            Assert.True(level.CheckLevelCompletion(HeroInside(first)));
            Assert.False(level.CheckLevelCompletion(new Rectangle(250, 200, 26, 28)));
        }

        [Fact]
        public void EveryLevel_HasExactlyOneSpawnTile_AndSpawnPointIsItsPosition()
        {
            var maps = LevelRepository.GetLevels();
            var level = Create();

            for (int index = 0; index < maps.Count; index++)
            {
                var spawns = new List<Vector2>();
                for (int y = 0; y < maps[index].Length; y++)
                    for (int x = 0; x < maps[index][y].Length; x++)
                        if (maps[index][y][x] == Level.SpawnChar) spawns.Add(new Vector2(x * 16, y * 16));

                Assert.Single(spawns);
                Assert.Equal(spawns[0], level.SpawnPoint);
                if (level.HasMoreLevels()) level.NextLevel();
            }
        }

        [Fact]
        public void SpawnTile_CreatesNoObject()
        {
            var factory = new LevelObjectFactory(null, null, null, null, null, null);

            Assert.Null(factory.CreateObject(Level.SpawnChar, Vector2.Zero, 16, null));
        }

        [Fact]
        public void SpawnPoint_FollowsTheCurrentLevel_AndResetLevel()
        {
            var level = Create();
            var first = level.SpawnPoint;

            level.NextLevel();
            level.ResetLevel(true);

            Assert.Equal(first, level.SpawnPoint);
        }

        // A hero-sized rectangle standing inside the door
        private static Rectangle HeroInside(Door door) => new Rectangle(door.Bounds.X + 2, door.Bounds.Y + 20, 26, 28);
    }
}
