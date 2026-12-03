using CherryCollector.Core;
using CherryCollector.Entities.Enemies;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    public class SnailTests
    {
        // A level (the snail's IWorldQuery) holding the given blocks
        private static LevelManager World(List<IGameObject> blocks, params IGameObject[] extra)
        {
            var level = TestWorld.EmptyLevel(extra);
            level.CurrentLevelObjects.AddRange(blocks);
            return level;
        }

        // Runs the snail and returns the (min X, max X) it reached
        private static (float min, float max) Patrol(Snail snail, int frames)
        {
            float min = snail.Position.X, max = snail.Position.X;
            for (int i = 0; i < frames; i++)
            {
                snail.Update(TestWorld.Frame());
                min = Math.Min(min, snail.Position.X);
                max = Math.Max(max, snail.Position.X);
            }
            return (min, max);
        }

        [Fact]
        public void TurnsAround_AtAWall()
        {
            var world = World(TestWorld.Floor(0, 400), new Tile(null, new Rectangle(160, 168, 16, 32)));
            var snail = new Snail(null, new Vector2(100, 184), world);

            var (_, max) = Patrol(snail, 120);

            Assert.True(max < 160, $"snail walked into the wall: maxX={max}");
            Assert.True(snail.Position.X < max, "snail should be heading back after the wall");
        }

        [Fact]
        public void TurnsAround_AtBothPlatformEdges_AndStaysOnThePlatform()
        {
            var world = World(TestWorld.Floor(100, 292)); // platform spans x 100..292
            var snail = new Snail(null, new Vector2(200, 184), world);

            var (min, max) = Patrol(snail, 900); // 15 s: several laps

            Assert.True(max + 20 <= 292 + 5, $"snail walked off the right edge: maxX={max}");
            Assert.True(min >= 100 - 6, $"snail walked off the left edge: minX={min}");
            Assert.True(max > 240 && min < 150, "snail should patrol the whole platform");
            Assert.Equal(184, snail.Position.Y);
        }

        [Fact]
        public void SnailPlacedInTheAir_FallsOntoTheNearestFloor_ThenPatrols()
        {
            // Two floors: the snail must stop on the upper one (top at y = 200), not fall to y = 300
            var world = World(TestWorld.Floor(0, 400, 200));
            world.CurrentLevelObjects.AddRange(TestWorld.Floor(0, 400, 300));
            var snail = new Snail(null, new Vector2(100, 40), world);

            for (int i = 0; i < 120; i++) snail.Update(TestWorld.Frame());

            Assert.Equal(200 - 16, snail.Position.Y); // flush on the upper floor
            float xAfterLanding = snail.Position.X;
            Patrol(snail, 30);
            Assert.NotEqual(xAfterLanding, snail.Position.X); // it walks again once landed
        }

        [Fact]
        public void SnailWithNoFloorBelow_FallsOutOfTheWorld_AndIsKilled()
        {
            var snail = new Snail(null, new Vector2(100, 40), World(new List<IGameObject>()));

            for (int i = 0; i < 600 && !snail.IsDead; i++) snail.Update(TestWorld.Frame());

            Assert.True(snail.IsDead);
        }

        [Fact]
        public void Snail_InALevelTallerThan2000Pixels_IsNotRemoved()
        {
            var rows = Enumerable.Repeat(".", 200).ToArray(); // 3200 px
            rows[0] = "P";
            var level = TestWorld.CreateLevelManager(null, rows);
            level.CurrentLevelObjects.AddRange(TestWorld.Floor(0, 400, 2500));
            var snail = new Snail(null, new Vector2(100, 2400), level);

            for (int i = 0; i < 60; i++) snail.Update(TestWorld.Frame());

            Assert.False(snail.IsDead);
            Assert.Equal(2500 - 16, snail.Position.Y);
        }

        [Fact]
        public void LevelManagerUpdate_MakesSnailsFall_WithoutTypeChecks()
        {
            var level = World(TestWorld.Floor(0, 400));
            var snail = new Snail(null, new Vector2(100, 100), level);
            level.CurrentLevelObjects.Add(snail);

            for (int i = 0; i < 90; i++) level.Update(TestWorld.Frame());

            Assert.Equal(200 - 16, snail.Position.Y);
        }
    }
}
