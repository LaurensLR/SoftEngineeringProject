using CherryCollector.Core;
using CherryCollector.Entities.World;
using CherryCollector.Systems;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    public class PhysicsManagerTests
    {
        private readonly FakeInput _input = new FakeInput();
        private readonly PhysicsManager _physics = new PhysicsManager();
        private readonly TestBody _body;
        private readonly List<IGameObject> _world;

        public PhysicsManagerTests()
        {
            _body = new TestBody { InputReader = _input, Position = new Vector2(100, TestWorld.StandingY) };
            _world = TestWorld.Floor(0, 800);
        }

        private void Step(int frames = 1)
        {
            for (int i = 0; i < frames; i++)
                _physics.Update(_body, _world, TestWorld.Frame());
        }

        private void Settle() => Step(30);

        /// <summary>Runs frames and returns the lowest Y reached (the apex of a jump).</summary>
        private float RunAndTrackApex(int frames)
        {
            float minY = _body.Position.Y;
            for (int i = 0; i < frames; i++)
            {
                Step();
                minY = Math.Min(minY, _body.Position.Y);
            }
            return minY;
        }

        [Fact]
        public void Hero_StandsOnTileFloor_WithoutSinking()
        {
            _body.Position = new Vector2(100, 100);

            Step(120);

            Assert.InRange(_body.Position.Y, TestWorld.StandingY, TestWorld.StandingY + 1);
        }

        [Fact]
        public void StandingOnFloor_StaysGroundedEveryFrame_FlushOnTheTileTop()
        {
            _body.Position = new Vector2(100, 100);
            Step(120); // fall and land

            for (int i = 0; i < 10; i++)
            {
                Step();
                Assert.True(_physics.IsGrounded, $"not grounded on standing frame {i}");
                Assert.Equal(TestWorld.StandingY, _body.Position.Y);
            }
        }

        [Fact]
        public void Bounce_CannotBeTurnedIntoAFullJump_ByCoyoteTime()
        {
            Settle();
            _physics.ApplyBounce();

            _input.Set(0, true);
            Step();

            // -350 bounce plus one frame of gravity; a jump would be -450 plus gravity
            Assert.True(_physics.Velocity.Y > -400, $"bounce became a jump: vy={_physics.Velocity.Y}");
        }

        [Fact]
        public void FreshJumpPress_WhenGrounded_Jumps()
        {
            Settle();

            _input.Set(0, true);
            Step();

            Assert.True(_physics.Velocity.Y < 0);
        }

        [Fact]
        public void HoldingJump_AfterLanding_DoesNotJumpAgain()
        {
            Settle();
            _input.Set(0, true);
            Step(90); // jump, rise, fall and land again with the key still held

            float apexAfterLanding = RunAndTrackApex(60);

            Assert.True(apexAfterLanding >= TestWorld.StandingY - 0.5f,
                $"Hero bunny-hopped: reached Y={apexAfterLanding} while the key stayed held");
        }

        [Fact]
        public void JumpPressedShortlyBeforeLanding_StillJumps_ThanksToBuffer()
        {
            // Falls ~6 px, so it lands in about 5 frames (0.08 s) after the press
            _body.Position = new Vector2(100, TestWorld.StandingY - 6);
            _input.Set(0, true);

            bool jumped = false;
            for (int i = 0; i < 30; i++)
            {
                Step();
                if (_physics.Velocity.Y < 0) jumped = true;
            }

            Assert.True(jumped);
        }

        [Fact]
        public void JumpPressedLongBeforeLanding_DoesNotJump()
        {
            // Falls 30 px (~0.2 s): the buffered press has expired by the time the hero lands
            _body.Position = new Vector2(100, TestWorld.StandingY - 30);
            _input.Set(0, true);
            Step();
            _input.Set(0, false);

            bool jumped = false;
            for (int i = 0; i < 60; i++)
            {
                Step();
                if (_physics.Velocity.Y < 0) jumped = true;
            }

            Assert.False(jumped);
        }

        [Fact]
        public void JumpShortlyAfterWalkingOffLedge_Works_ThanksToCoyoteTime()
        {
            WalkOffLedge();
            Step(3); // ~0.05 s in mid-air, no input

            _input.Set(1, true);
            Step();

            Assert.True(_physics.Velocity.Y < 0);
        }

        [Fact]
        public void JumpLongAfterWalkingOffLedge_DoesNothing()
        {
            WalkOffLedge();
            Step(18); // ~0.3 s in mid-air

            _input.Set(1, true);
            Step();

            Assert.True(_physics.Velocity.Y > 0);
        }

        // Floor only under x < 96; keep walking right until the hero has fully left it
        private void WalkOffLedge()
        {
            _world.Clear();
            _world.AddRange(TestWorld.Floor(0, 96)); // tiles end exactly at x = 96
            _body.Position = new Vector2(50, TestWorld.StandingY);
            Settle();

            _input.Set(1, false);
            for (int i = 0; i < 120 && _body.Position.X < 96; i++) Step();
            Assert.True(_body.Position.X >= 96, "test setup: hero never left the ledge");
            _input.Set(0, false);
        }

        [Fact]
        public void ReleasingJumpEarly_GivesLowerApexThanHolding()
        {
            Settle();
            _input.Set(0, true);
            float heldApex = RunAndTrackApex(60);

            _input.Set(0, false);
            Step(60);
            Settle();
            _input.Set(0, true);
            Step();
            _input.Set(0, false); // tap
            float tappedApex = RunAndTrackApex(60);

            float heldRise = TestWorld.StandingY - heldApex;
            float tappedRise = TestWorld.StandingY - tappedApex;
            Assert.True(heldRise > 40, $"held jump too low: {heldRise}");
            Assert.True(tappedRise < heldRise * 0.5f, $"tap {tappedRise} should be much lower than hold {heldRise}");
        }

        [Fact]
        public void FallSpeed_IsCappedAt600()
        {
            _world.Clear();
            _body.Position = new Vector2(100, 0);

            Step(120);

            Assert.Equal(600f, _physics.Velocity.Y);
        }

        [Fact]
        public void WallOnTheRight_BlocksHorizontalMovement()
        {
            _world.AddRange(Wall(200));
            _body.Position = new Vector2(100, TestWorld.StandingY);
            _input.Set(1, false);

            Step(120);

            Assert.True(_body.Position.X + _body.Width <= 200.01f, $"hero passed the wall: X={_body.Position.X}");
            Assert.True(_body.Position.X > 150, "hero should have walked up to the wall");
        }

        [Fact]
        public void LevelEdge_UsesTheWorldWidth_NotTheScreenWidth()
        {
            _world.AddRange(TestWorld.Floor(800, 1600));
            _physics.WorldWidth = 1200;
            _body.Position = new Vector2(900, TestWorld.StandingY);
            _input.Set(1, false);

            Step(300);

            Assert.InRange(_body.Position.X + _body.Width, 1199f, 1200.01f);
        }

        [Fact]
        public void WallOnTheLeft_BlocksHorizontalMovement()
        {
            _world.AddRange(Wall(50));
            _body.Position = new Vector2(150, TestWorld.StandingY);
            _input.Set(-1, false);

            Step(120);

            Assert.True(_body.Position.X >= 66 - 0.01f, $"hero passed the wall: X={_body.Position.X}");
            Assert.True(_body.Position.X < 80, "hero should have walked up to the wall");
        }

        // A 2 tile high wall standing on the floor, left edge at x
        private static List<IGameObject> Wall(int x) => new List<IGameObject>
        {
            new Tile(null, new Rectangle(x, TestWorld.FloorY - 32, 16, 16)),
            new Tile(null, new Rectangle(x, TestWorld.FloorY - 16, 16, 16)),
        };
    }
}
