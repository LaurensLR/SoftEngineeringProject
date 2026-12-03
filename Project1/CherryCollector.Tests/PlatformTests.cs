using CherryCollector.Core;
using CherryCollector.Entities.World;
using CherryCollector.Systems;
using CherryCollector.Systems.Input;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    /// <summary>One-way platforms (C1) and moving platforms (C2).</summary>
    public class PlatformTests
    {
        private readonly FakeInput _input = new FakeInput();
        private readonly PhysicsManager _physics = new PhysicsManager();
        private readonly TestBody _body = new TestBody();

        private void Step(List<IGameObject> world, int frames = 1)
        {
            for (int i = 0; i < frames; i++)
                _physics.Update(_body, _input.ReadInput(), world, TestWorld.Frame());
        }

        private static List<IGameObject> FloorAnd(params IGameObject[] objects)
        {
            var world = TestWorld.Floor(0, 800);
            world.AddRange(objects);
            return world;
        }

        // A plank whose top is 50 px above the floor top (y 150 against 200); its 6 px end at y 156
        private static OneWayPlatform Plank() => new OneWayPlatform(new Vector2(96, 150));

        private const float OnPlank = 150 - 28;

        // ===== One-way platform =====

        [Fact]
        public void OneWay_ABodyFallingFromAbove_LandsOnTop()
        {
            var world = FloorAnd(Plank());
            _body.Position = new Vector2(100, 60);

            Step(world, 90);

            Assert.True(_physics.IsGrounded);
            Assert.Equal(OnPlank, _body.Position.Y);
        }

        [Fact]
        public void OneWay_JumpingFromBelow_PassesThroughAndLandsOnTop()
        {
            var world = FloorAnd(Plank());
            _body.Position = new Vector2(100, TestWorld.StandingY);
            Step(world, 20);

            _input.Set(0, jump: true);
            float highest = _body.Position.Y;
            for (int i = 0; i < 80; i++)
            {
                Step(world);
                highest = Math.Min(highest, _body.Position.Y);
            }

            Assert.True(highest < OnPlank, "the jump should go up through the plank");
            Assert.True(_physics.IsGrounded);
            Assert.InRange(_body.Position.Y, OnPlank - 0.01f, OnPlank + 0.01f); // float rounding after a long fall
        }

        [Fact]
        public void OneWay_WalkingIntoItFromTheSide_IsNotStopped()
        {
            // A plank at body height, right next to the walking path
            var world = FloorAnd(new OneWayPlatform(new Vector2(130, 180)));
            _body.Position = new Vector2(100, TestWorld.StandingY);
            Step(world, 5);

            _input.Set(1, jump: false);
            Step(world, 60);

            Assert.True(_body.Position.X > 150, $"the body should walk straight through: x={_body.Position.X}");
        }

        [Fact]
        public void OneWay_StandingOnItStaysGrounded_FlushOnTheTop()
        {
            var world = FloorAnd(Plank());
            _body.Position = new Vector2(100, OnPlank);

            for (int i = 0; i < 20; i++)
            {
                Step(world);
                Assert.True(_physics.IsGrounded, $"not grounded on frame {i}");
                Assert.Equal(OnPlank, _body.Position.Y);
            }
        }

        [Fact]
        public void OneWay_PressingDown_DropsThroughToTheFloor()
        {
            var world = FloorAnd(Plank());
            _body.Position = new Vector2(100, OnPlank);
            Step(world, 5);

            _input.Set(0, jump: false, down: true);
            Step(world);
            _input.Set(0, jump: false, down: false);
            Step(world, 90);

            Assert.True(_physics.IsGrounded);
            Assert.Equal(TestWorld.StandingY, _body.Position.Y);
        }

        [Fact]
        public void OneWay_DroppingLandsOnAPlankOneTileBelow()
        {
            var lower = new OneWayPlatform(new Vector2(Plank().Bounds.X, Plank().Bounds.Y + 16));
            var world = FloorAnd(Plank(), lower);
            _body.Position = new Vector2(100, OnPlank);
            Step(world, 5);

            _input.Set(0, jump: false, down: true);
            Step(world);
            _input.Set(0, jump: false, down: false);
            Step(world, 90);

            Assert.Equal(OnPlank + 16, _body.Position.Y);
        }

        [Fact]
        public void OneWay_HoldingDownWithoutAFreshPress_DoesNotDrop()
        {
            var world = FloorAnd(Plank());
            _body.Position = new Vector2(100, 60);
            _input.Set(0, jump: false, down: true); // Down goes down while falling: that press is lost in the air
            Step(world, 90);                        // and holding it on the platform is no fresh press

            Assert.Equal(OnPlank, _body.Position.Y);
        }

        [Fact]
        public void OneWay_DropPressedOnSolidFloor_LeavesTheBodyStanding()
        {
            var world = FloorAnd();
            _body.Position = new Vector2(100, TestWorld.StandingY);
            Step(world, 5);

            _input.Set(0, jump: false, down: true);
            Step(world, 10);

            Assert.True(_physics.IsGrounded);
            Assert.Equal(TestWorld.StandingY, _body.Position.Y);
        }

        [Fact]
        public void OneWay_ItIsNotSolidForSnails()
        {
            // Snails read Block objects through IWorldQuery; a plank must not be one of them
            Assert.NotEqual(CollisionType.Block, Plank().CollisionType);
            Assert.Equal(CollisionType.OneWay, Plank().CollisionType);
        }

        [Fact]
        public void InputState_DropPressed_SurvivesCombining()
        {
            var merged = new InputState(DownHeld: true).CombineWith(new InputState(DropPressed: true));

            Assert.True(merged.DownHeld);
            Assert.True(merged.DropPressed);
            Assert.False(InputState.None.DropPressed);
        }

        // ===== Moving platform =====

        private static void Run(MovingPlatform platform, int frames)
        {
            for (int i = 0; i < frames; i++) platform.Update(TestWorld.Frame());
        }

        [Fact]
        public void MovingPlatform_Horizontal_TravelsSixTilesAndBack()
        {
            var platform = new MovingPlatform(new Vector2(100, 150), vertical: false);

            Run(platform, 144); // 2.4 s at 40 px/s: the far end
            Assert.InRange(platform.Bounds.X, 100 + 96 - 1, 100 + 96);
            Assert.Equal(150, platform.Bounds.Y);

            Run(platform, 144); // and back
            Assert.InRange(platform.Bounds.X, 100, 101);
        }

        [Fact]
        public void MovingPlatform_Vertical_TravelsUp()
        {
            var platform = new MovingPlatform(new Vector2(100, 300), vertical: true);

            Run(platform, 144);

            Assert.Equal(100, platform.Bounds.X);
            Assert.InRange(platform.Bounds.Y, 300 - 96, 300 - 96 + 1);
        }

        [Fact]
        public void MovingPlatform_DeltaIsTheWholePixelsMovedInTheLastUpdate()
        {
            var platform = new MovingPlatform(new Vector2(100, 150), vertical: false);
            int total = 0;

            for (int i = 0; i < 60; i++)
            {
                platform.Update(TestWorld.Frame());
                Assert.InRange(platform.Delta.X, 0, 1);
                Assert.Equal(0, platform.Delta.Y);
                total += platform.Delta.X;
            }

            Assert.Equal(platform.Bounds.X - 100, total);
        }

        [Fact]
        public void MovingPlatform_NeighbouringPieces_MoveTogether()
        {
            var a = new MovingPlatform(new Vector2(100, 150), vertical: false);
            var b = new MovingPlatform(new Vector2(116, 150), vertical: false);

            for (int i = 0; i < 300; i++)
            {
                a.Update(TestWorld.Frame());
                b.Update(TestWorld.Frame());
                Assert.Equal(a.Bounds.X + 16, b.Bounds.X);
            }
        }

        [Fact]
        public void MovingPlatform_FarBounds_IsTheEndOfThePath()
        {
            Assert.Equal(new Point(100 + 96, 150), new MovingPlatform(new Vector2(100, 150), false).FarBounds.Location);
            Assert.Equal(new Point(100, 300 - 96), new MovingPlatform(new Vector2(100, 300), true).FarBounds.Location);
        }

        private Hero HeroOn(MovingPlatform platform, out Levels.LevelManager level)
        {
            level = TestWorld.EmptyLevel(platform);
            var hero = TestWorld.CreateHero(_input, level, new Vector2(platform.Bounds.X, platform.Bounds.Y - 28));
            hero.Update(TestWorld.Frame()); // one frame on the platform: the hero now knows what it stands on
            return hero;
        }

        [Fact]
        public void MovingPlatform_Horizontal_CarriesTheHero()
        {
            var platform = new MovingPlatform(new Vector2(96, 150), vertical: false);
            var hero = HeroOn(platform, out var level);
            float startX = hero.Position.X;

            for (int i = 0; i < 90; i++)
            {
                level.Update(TestWorld.Frame());
                hero.Update(TestWorld.Frame());
            }

            Assert.True(platform.Bounds.X - 96 >= 55, "the platform should have moved");
            Assert.Equal(startX + (platform.Bounds.X - 96), hero.Position.X);
            Assert.Equal(150 - 28, hero.Position.Y);
        }

        [Fact]
        public void MovingPlatform_Vertical_CarriesTheHeroUp_AndStaysUnderTheFeet()
        {
            var platform = new MovingPlatform(new Vector2(96, 300), vertical: true);
            var hero = HeroOn(platform, out var level);

            for (int i = 0; i < 120; i++)
            {
                level.Update(TestWorld.Frame());
                hero.Update(TestWorld.Frame());
                Assert.Equal(platform.Bounds.Y - 28, hero.Position.Y);
            }

            Assert.True(platform.Bounds.Y < 300 - 60, "the platform should have risen");
        }

        [Fact]
        public void MovingPlatform_Vertical_CarriesTheHeroDown_OnTheWayBack()
        {
            var platform = new MovingPlatform(new Vector2(96, 300), vertical: true);
            var hero = HeroOn(platform, out var level);

            for (int i = 0; i < 288; i++) // up and all the way back
            {
                level.Update(TestWorld.Frame());
                hero.Update(TestWorld.Frame());
            }

            Assert.InRange(platform.Bounds.Y, 299, 300);
            Assert.Equal(platform.Bounds.Y - 28, hero.Position.Y);
        }

        [Fact]
        public void MovingPlatform_AHeroThatJumpsOff_IsNoLongerCarried()
        {
            var platform = new MovingPlatform(new Vector2(96, 150), vertical: false);
            var hero = HeroOn(platform, out var level);
            for (int i = 0; i < 10; i++)
            {
                level.Update(TestWorld.Frame());
                hero.Update(TestWorld.Frame());
            }

            _input.Set(0, jump: true);
            level.Update(TestWorld.Frame());
            hero.Update(TestWorld.Frame());
            _input.Set(0, jump: false);
            float x = hero.Position.X;
            for (int i = 0; i < 10; i++)
            {
                level.Update(TestWorld.Frame());
                hero.Update(TestWorld.Frame());
            }

            Assert.Equal(x, hero.Position.X);
        }

        [Fact]
        public void MovingPlatform_AWallStopsTheCarriedHero_AndThePlatformSlidesAway()
        {
            var platform = new MovingPlatform(new Vector2(96, 150), vertical: false);
            var wall = new Tile(null, new Rectangle(140, 130, 16, 16)); // at body height, above the plank's path
            var hero = HeroOn(platform, out var level);
            level.CurrentLevelObjects.Add(wall);

            for (int i = 0; i < 90; i++)
            {
                level.Update(TestWorld.Frame());
                hero.Update(TestWorld.Frame());
                Assert.True(hero.Bounds.Right <= wall.Bounds.Left, $"the hero went into the wall on frame {i}");
            }

            Assert.Equal(wall.Bounds.Left - hero.Width, hero.Position.X);
        }

        [Fact]
        public void MovingPlatform_ACeilingStopsTheLiftedHero()
        {
            var platform = new MovingPlatform(new Vector2(96, 300), vertical: true);
            var ceiling = new Tile(null, new Rectangle(96, 246, 16, 16)); // its bottom is 10 px above the hero's head
            var hero = HeroOn(platform, out var level);
            level.CurrentLevelObjects.Add(ceiling);

            for (int i = 0; i < 90; i++)
            {
                level.Update(TestWorld.Frame());
                hero.Update(TestWorld.Frame());
                Assert.True(hero.Position.Y >= ceiling.Bounds.Bottom, $"the hero went into the ceiling on frame {i}");
            }
        }

        [Fact]
        public void StompBounce_DoesNotWeakenASpringLaunchOfTheSameFrame()
        {
            _physics.ApplySpringBounce();
            _physics.ApplyStompBounce();

            Assert.Equal(-650f, _physics.Velocity.Y);
        }
    }
}
