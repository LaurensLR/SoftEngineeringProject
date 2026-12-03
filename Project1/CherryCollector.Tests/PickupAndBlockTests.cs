using CherryCollector.Core;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using CherryCollector.Systems;
using CherryCollector.Systems.Events;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    /// <summary>Extra life (C4), crumbling block (C5), spring pad (C8) and golden cherry (C10).</summary>
    public class PickupAndBlockTests
    {
        private readonly GameEvents _events = new GameEvents();
        private readonly FakeInput _input = new FakeInput();

        private static void Step(Hero hero, int frames = 1)
        {
            for (int i = 0; i < frames; i++) hero.Update(TestWorld.Frame());
        }

        private Hero HeroAt(Vector2 position, GameSettings settings = null, params IGameObject[] objects)
        {
            var level = TestWorld.EmptyLevel(objects);
            level.CurrentLevelObjects.AddRange(TestWorld.Floor(0, 800));
            return TestWorld.CreateHero(_input, level, position, settings, _events);
        }

        private Hero HurtHero(out Spike spike)
        {
            // Standing on a spike costs one life (3 -> 2)
            spike = new Spike(null, new Vector2(100, 187));
            var hero = HeroAt(new Vector2(98, TestWorld.StandingY), null, spike);
            Step(hero);
            Assert.Equal(2, hero.Lives);
            return hero;
        }

        // ===== Extra life =====

        [Fact]
        public void ExtraLife_GivesOneLife_PublishesTheEvent_AndIsCollected()
        {
            var hero = HurtHero(out _);
            var heart = new ExtraLife(new Vector2(0, 0), _events);
            var taken = new List<ExtraLifeCollected>();
            _events.Subscribe<ExtraLifeCollected>(taken.Add);

            heart.OnCollision(hero);

            Assert.Equal(3, hero.Lives);
            Assert.True(heart.IsCollected);
            Assert.Single(taken);
        }

        [Fact]
        public void ExtraLife_WithFullLives_StaysInTheLevel_ForLater()
        {
            var hero = HeroAt(new Vector2(0, TestWorld.StandingY));
            var heart = new ExtraLife(new Vector2(0, 0), _events);

            heart.OnCollision(hero);

            Assert.Equal(3, hero.Lives);
            Assert.False(heart.IsCollected);
        }

        [Fact]
        public void ExtraLife_NeverGoesAboveMaxLives_AndHardcoreHasOne()
        {
            var hero = HurtHero(out _);
            Assert.True(hero.TryGainLife());
            Assert.False(hero.TryGainLife());
            Assert.Equal(3, hero.Lives);

            var hardcore = HeroAt(new Vector2(0, TestWorld.StandingY), new GameSettings { Hardcore = true });
            Assert.False(hardcore.TryGainLife());
            Assert.Equal(1, hardcore.Lives);
        }

        [Fact]
        public void ExtraLife_OnlyTheHeroCanTakeIt()
        {
            var heart = new ExtraLife(Vector2.Zero, _events);

            heart.OnCollision(new Cherry(null, Vector2.Zero));

            Assert.False(heart.IsCollected);
        }

        [Fact]
        public void ExtraLife_ATakenHeart_IsRemovedByLevelManager()
        {
            var level = TestWorld.CreateLevelManager(_events, new[] { "P.H.D", "#####" });
            var hero = HurtHero(out _); // 2 lives, so the heart is taken
            var heart = level.CurrentLevelObjects.OfType<ExtraLife>().Single();

            heart.OnCollision(hero);
            level.Update(TestWorld.Frame());

            Assert.Empty(level.CurrentLevelObjects.OfType<ExtraLife>());
        }

        // ===== Golden cherry =====

        [Fact]
        public void GoldenCherry_IsNotNeededForTheDoor_AndNotCountedAsACherry()
        {
            var level = TestWorld.CreateLevelManager(_events, new[] { "P.C*.D", "######" });

            Assert.Equal(1, level.CherriesTotal);
            Assert.Equal(1, level.GoldenCherriesTotal);
            Assert.False(level.AllCherriesCollected());

            level.CurrentLevelObjects.OfType<Cherry>().Single().OnCollision(new StubHero());

            Assert.True(level.AllCherriesCollected(), "the golden cherry is still there, the door does not care");
            Assert.Equal(1, level.CherriesCollected);
            Assert.Single(level.CurrentLevelObjects.OfType<GoldenCherry>());
        }

        [Fact]
        public void GoldenCherry_AllowsALevelWithNoNormalCherriesToKeepItsDoorOpen()
        {
            var level = TestWorld.CreateLevelManager(_events, new[] { "P.*.D", "#####" });

            Assert.True(level.AllCherriesCollected());
            Assert.Equal(0, level.CherriesTotal);
        }

        [Fact]
        public void GoldenCherry_WhenCollected_PublishesOnce_AndIsRemoved()
        {
            var level = TestWorld.CreateLevelManager(_events, new[] { "P.*.D", "#####" });
            var golden = level.CurrentLevelObjects.OfType<GoldenCherry>().Single();
            var taken = new List<GoldenCherryCollected>();
            _events.Subscribe<GoldenCherryCollected>(taken.Add);

            golden.OnCollision(new StubHero());
            golden.OnCollision(new StubHero());
            level.Update(TestWorld.Frame());

            Assert.Single(taken);
            Assert.True(golden.IsCollected);
            Assert.Empty(level.CurrentLevelObjects.OfType<GoldenCherry>());
        }

        [Fact]
        public void GameStats_CountsGoldenCherriesPerLevel_AndTheTotalAvailable()
        {
            var stats = new GameStats(_events);
            var level = TestWorld.CreateLevelManager(_events,
                new[] { "P.**D", "#####" },
                new[] { "P.*.D", "#####" });
            _events.Publish(new GameStarted());
            level.ResetLevel(true);

            level.CurrentLevelObjects.OfType<GoldenCherry>().First().OnCollision(new StubHero());
            level.NextLevel();
            level.CurrentLevelObjects.OfType<GoldenCherry>().First().OnCollision(new StubHero());

            Assert.Equal(1, stats.Levels[1].GoldenCherries);
            Assert.Equal(2, stats.Levels[1].GoldenCherriesTotal);
            Assert.Equal(1, stats.Levels[2].GoldenCherries);
            Assert.Equal(1, stats.Levels[2].GoldenCherriesTotal);
            Assert.Equal(2, stats.TotalGoldenCherries);
            Assert.Equal(3, stats.TotalGoldenCherriesAvailable);
        }

        [Fact]
        public void GameStats_ARestartedLevel_FindsItsGoldenCherriesAgain()
        {
            var stats = new GameStats(_events);
            var level = TestWorld.CreateLevelManager(_events, new[] { "P.*.D", "#####" });
            _events.Publish(new GameStarted());
            level.ResetLevel(true);
            level.CurrentLevelObjects.OfType<GoldenCherry>().Single().OnCollision(new StubHero());
            Assert.Equal(1, stats.TotalGoldenCherries);

            level.ResetLevel(); // retry after a game over: the cherry is back

            Assert.Equal(0, stats.TotalGoldenCherries);
            Assert.Single(level.CurrentLevelObjects.OfType<GoldenCherry>());
        }

        // ===== Crumbling block =====

        private static void Run(CrumblingBlock block, float seconds)
        {
            for (int i = 0; i < (int)Math.Round(seconds * 60); i++) block.Update(TestWorld.Frame());
        }

        [Fact]
        public void CrumblingBlock_IsSolidUntilSomeoneStandsOnIt()
        {
            var block = new CrumblingBlock(new Vector2(0, 0), _events);

            Run(block, 5);

            Assert.Equal(CrumbleState.Solid, block.State);
            Assert.Equal(CollisionType.Block, block.CollisionType);
        }

        [Fact]
        public void CrumblingBlock_ShakesForHalfASecond_StillSolid_ThenFallsAway()
        {
            var block = new CrumblingBlock(new Vector2(0, 0), _events);
            var crumbled = new List<BlockCrumbled>();
            _events.Subscribe<BlockCrumbled>(crumbled.Add);

            block.OnStoodOn();
            Run(block, 0.4f);
            Assert.Equal(CrumbleState.Shaking, block.State);
            Assert.Equal(CollisionType.Block, block.CollisionType);
            Assert.Empty(crumbled);

            Run(block, 0.15f);
            Assert.Equal(CrumbleState.Gone, block.State);
            Assert.Equal(CollisionType.None, block.CollisionType);
            Assert.Single(crumbled);
        }

        [Fact]
        public void CrumblingBlock_ComesBackThreeSecondsAfterFalling()
        {
            var block = new CrumblingBlock(new Vector2(0, 0), _events);
            block.OnStoodOn();
            Run(block, CrumblingBlock.ShakeSeconds + 0.05f);

            Run(block, 2.8f);
            Assert.Equal(CrumbleState.Gone, block.State);

            Run(block, 0.4f);
            Assert.Equal(CrumbleState.Solid, block.State);
            Assert.Equal(CollisionType.Block, block.CollisionType);
        }

        [Fact]
        public void CrumblingBlock_WaitsToComeBackWhileTheHeroIsInItsPlace()
        {
            // Head height of a hero on the floor
            var block = new CrumblingBlock(new Vector2(96, TestWorld.StandingY - 8), _events);
            block.OnStoodOn();
            Run(block, CrumblingBlock.ShakeSeconds + 0.05f);
            var level = TestWorld.EmptyLevel(block);
            level.CurrentLevelObjects.AddRange(TestWorld.Floor(0, 800));
            var hero = TestWorld.CreateHero(_input, level, new Vector2(96, TestWorld.StandingY), null, _events);

            for (int i = 0; i < 240; i++) { level.Update(TestWorld.Frame()); hero.Update(TestWorld.Frame()); }
            Assert.Equal(CrumbleState.Gone, block.State);
            Assert.Equal(TestWorld.StandingY, hero.Position.Y);

            hero.Respawn(new Vector2(300, TestWorld.StandingY)); // out of the way
            for (int i = 0; i < 3; i++) { level.Update(TestWorld.Frame()); hero.Update(TestWorld.Frame()); }
            Assert.Equal(CrumbleState.Solid, block.State);
        }

        [Fact]
        public void CrumblingBlock_StandingOnItAgainWhileShaking_DoesNotRestartTheTimer()
        {
            var block = new CrumblingBlock(new Vector2(0, 0), _events);
            block.OnStoodOn();
            Run(block, 0.3f);

            block.OnStoodOn();
            Run(block, 0.3f);

            Assert.Equal(CrumbleState.Gone, block.State);
        }

        [Fact]
        public void CrumblingBlock_TheHeroStandingOnIt_StartsItAndFallsWhenItIsGone()
        {
            var block = new CrumblingBlock(new Vector2(96, TestWorld.FloorY), _events);
            var level = TestWorld.EmptyLevel(block);
            var hero = TestWorld.CreateHero(_input, level, new Vector2(96, TestWorld.StandingY), null, _events);

            for (int i = 0; i < 10; i++) { level.Update(TestWorld.Frame()); hero.Update(TestWorld.Frame()); }
            Assert.Equal(CrumbleState.Shaking, block.State);
            Assert.Equal(TestWorld.StandingY, hero.Position.Y);

            for (int i = 0; i < 40; i++) { level.Update(TestWorld.Frame()); hero.Update(TestWorld.Frame()); }

            Assert.Equal(CrumbleState.Gone, block.State);
            Assert.True(hero.Position.Y > TestWorld.StandingY + 20, "the hero falls with the block");
        }

        [Fact]
        public void CrumblingBlock_TheHeroPassingBelowIt_DoesNotStartIt()
        {
            var block = new CrumblingBlock(new Vector2(96, 100), _events);
            var level = TestWorld.EmptyLevel(block);
            level.CurrentLevelObjects.AddRange(TestWorld.Floor(0, 800));
            var hero = TestWorld.CreateHero(_input, level, new Vector2(96, TestWorld.StandingY), null, _events);

            for (int i = 0; i < 30; i++) { level.Update(TestWorld.Frame()); hero.Update(TestWorld.Frame()); }

            Assert.Equal(CrumbleState.Solid, block.State);
        }

        // ===== Spring pad =====

        [Fact]
        public void Spring_ThrowsTheHeroMuchHigherThanAJump_AndPublishesTheEvent()
        {
            var spring = new Spring(new Vector2(96, TestWorld.FloorY - 16));
            var hero = HeroAt(new Vector2(98, 100), null, spring);
            var bounces = new List<SpringBounced>();
            _events.Subscribe<SpringBounced>(bounces.Add);

            float highest = float.MaxValue;
            for (int i = 0; i < 200; i++)
            {
                Step(hero);
                highest = Math.Min(highest, hero.Position.Y);
            }

            Assert.NotEmpty(bounces);
            // a normal jump lifts the feet about 64 px; the spring about 140 px above the pad
            Assert.True(highest < TestWorld.StandingY - 110, $"apex y={highest}");
            Assert.Equal(3, hero.Lives);
        }

        [Fact]
        public void Spring_AWalkingHeroGetsBounced_TooEvenWithoutFalling()
        {
            var spring = new Spring(new Vector2(130, TestWorld.FloorY - 16));
            var hero = HeroAt(new Vector2(100, TestWorld.StandingY), null, spring);
            Step(hero, 5);
            int bounces = 0;
            _events.Subscribe<SpringBounced>(_ => bounces++);

            _input.Set(1, jump: false);
            for (int i = 0; i < 30 && bounces == 0; i++) Step(hero);

            Assert.Equal(1, bounces);
            Assert.True(hero.Velocity.Y < -400);
        }

        [Fact]
        public void Spring_AHeroThatIsRisingPastIt_IsNotBouncedAgain()
        {
            var spring = new Spring(new Vector2(96, TestWorld.FloorY - 16));
            var hero = HeroAt(new Vector2(98, 100), null, spring);
            int bounces = 0;
            _events.Subscribe<SpringBounced>(_ => bounces++);

            for (int i = 0; i < 20; i++) Step(hero); // lands on the pad, bounces, is now rising through its hitbox

            Assert.Equal(1, bounces);
        }

        [Fact]
        public void Spring_IsNotSolid_AndSquashesWhenTouched()
        {
            var spring = new Spring(new Vector2(0, 0));

            Assert.Equal(CollisionType.Spring, spring.CollisionType);
            Assert.False(spring.IsPressed);

            spring.OnCollision(new StubHero());
            Assert.True(spring.IsPressed);

            for (int i = 0; i < 20; i++) spring.Update(TestWorld.Frame());
            Assert.False(spring.IsPressed);
        }

        // ===== The map characters =====

        [Theory]
        [InlineData('-', typeof(OneWayPlatform))]
        [InlineData('=', typeof(MovingPlatform))]
        [InlineData('|', typeof(MovingPlatform))]
        [InlineData('F', typeof(Checkpoint))]
        [InlineData('H', typeof(ExtraLife))]
        [InlineData('%', typeof(CrumblingBlock))]
        [InlineData('J', typeof(Spring))]
        [InlineData('*', typeof(GoldenCherry))]
        public void DefaultObjects_RegistersTheNewMapCharacters(char symbol, Type expected)
        {
            var created = TestWorld.Factory().CreateObject(symbol, new Vector2(32, 48), null);

            Assert.IsType(expected, created);
        }

        [Fact]
        public void DefaultObjects_BarAndEqualsSignMoveInDifferentDirections()
        {
            var horizontal = (MovingPlatform)TestWorld.Factory().CreateObject('=', new Vector2(32, 160), null);
            var vertical = (MovingPlatform)TestWorld.Factory().CreateObject('|', new Vector2(32, 160), null);

            Assert.True(horizontal.FarBounds.X > horizontal.Bounds.X);
            Assert.Equal(horizontal.Bounds.Y, horizontal.FarBounds.Y);
            Assert.True(vertical.FarBounds.Y < vertical.Bounds.Y);
            Assert.Equal(vertical.Bounds.X, vertical.FarBounds.X);
        }
    }
}
