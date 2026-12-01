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
            var alive = new Snail(null, new Vector2(100, 100));
            var dead = new Snail(null, new Vector2(200, 100));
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
            var door = level.CurrentLevelObjects.OfType<Door>().First();
            door.OnCollision(new StubHero());

            Assert.False(level.CheckLevelCompletion());
            Assert.True(level.IsPlayerAtLockedDoor());

            Collect(level, level.CherriesTotal);

            Assert.True(level.CheckLevelCompletion());
            Assert.False(level.IsPlayerAtLockedDoor());
        }

        [Fact]
        public void CheckLevelCompletion_IsFalseWhenPlayerIsNotAtTheDoor()
        {
            var level = Create();
            Collect(level, level.CherriesTotal);

            Assert.False(level.CheckLevelCompletion());
        }
    }
}
