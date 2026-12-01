using CherryCollector.Core;
using CherryCollector.Entities.Enemies;
using CherryCollector.Entities.World;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    public class SnailTests
    {
        // Runs the snail and returns the (min X, max X) it reached
        private static (float min, float max) Patrol(Snail snail, List<IGameObject> world, int frames)
        {
            float min = snail.Position.X, max = snail.Position.X;
            for (int i = 0; i < frames; i++)
            {
                snail.Update(TestWorld.Frame(), world);
                min = Math.Min(min, snail.Position.X);
                max = Math.Max(max, snail.Position.X);
            }
            return (min, max);
        }

        [Fact]
        public void TurnsAround_AtAWall()
        {
            var world = TestWorld.Floor(0, 400);
            world.Add(new Tile(null, new Rectangle(160, 168, 16, 32)));
            var snail = new Snail(null, new Vector2(100, 184));

            var (_, max) = Patrol(snail, world, 120);

            Assert.True(max < 160, $"snail walked into the wall: maxX={max}");
            Assert.True(snail.Position.X < max, "snail should be heading back after the wall");
        }

        [Fact]
        public void TurnsAround_AtBothPlatformEdges_AndStaysOnThePlatform()
        {
            var world = TestWorld.Floor(100, 292); // platform spans x 100..292
            var snail = new Snail(null, new Vector2(200, 184));

            var (min, max) = Patrol(snail, world, 900); // 15 s: several laps

            Assert.True(max + 20 <= 292 + 5, $"snail walked off the right edge: maxX={max}");
            Assert.True(min >= 100 - 6, $"snail walked off the left edge: minX={min}");
            Assert.True(max > 240 && min < 150, "snail should patrol the whole platform");
        }
    }
}
