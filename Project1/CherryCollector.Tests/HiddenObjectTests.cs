using CherryCollector.Core;
using CherryCollector.Entities.Enemies;
using CherryCollector.Entities.World;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    /// <summary>
    /// Objects that are gone (dead, collected, crumbled, parked) must not be drawn any more.
    /// Draw gets no SpriteBatch here, so drawing anything would throw.
    /// </summary>
    public class HiddenObjectTests
    {
        private static void AssertDrawsNothing(IGameObject gameObject) => Assert.Null(Record.Exception(() => gameObject.Draw(null)));

        private static void AssertDrawsSomething(IGameObject gameObject) => Assert.NotNull(Record.Exception(() => gameObject.Draw(null)));

        [Fact]
        public void DeadEnemies_AreNotDrawn()
        {
            var level = TestWorld.EmptyLevel();
            Entities.Base.Enemy[] enemies =
            {
                new Snail(null, new Vector2(100, 100), level),
                new Frog(new Vector2(100, 100), level),
                new Turret(new Vector2(100, 100), level),
            };

            foreach (var enemy in enemies)
            {
                AssertDrawsSomething(enemy);
                enemy.Kill();
                AssertDrawsNothing(enemy);
            }
        }

        [Fact]
        public void CollectedCherries_AreNotDrawn()
        {
            IGameObject[] cherries = { new Cherry(null, Vector2.Zero), new GoldenCherry(Vector2.Zero) };

            foreach (var cherry in cherries)
            {
                AssertDrawsSomething(cherry);
                cherry.OnCollision(new StubHero());
                AssertDrawsNothing(cherry);
            }
        }

        [Fact]
        public void Projectile_IsOnlyDrawnInFlight()
        {
            var shot = new Projectile(TestWorld.EmptyLevel());
            AssertDrawsNothing(shot);

            shot.Fire(new Vector2(100, 100), 1);
            AssertDrawsSomething(shot);

            shot.OnCollision(new StubHero());
            AssertDrawsNothing(shot);
        }

        [Fact]
        public void CrumblingBlock_FallsOutOfView_ThenIsDrawnAgainWhenItIsBack()
        {
            var block = new CrumblingBlock(Vector2.Zero);
            block.OnStoodOn();

            Run(block, CrumblingBlock.ShakeSeconds + 0.1f);
            AssertDrawsSomething(block); // the falling piece

            Run(block, 1f);
            AssertDrawsNothing(block);

            Run(block, CrumblingBlock.GoneSeconds);
            AssertDrawsSomething(block);
        }

        private static void Run(IGameObject gameObject, float seconds)
        {
            for (int i = 0; i < (int)(seconds * 60); i++) gameObject.Update(TestWorld.Frame());
        }
    }
}
