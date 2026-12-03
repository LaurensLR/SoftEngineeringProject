using CherryCollector.Core;
using CherryCollector.Entities.Enemies;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using CherryCollector.Systems.Events;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    /// <summary>The bat, the frog (C6) and the turret with its projectiles (C7).</summary>
    public class EnemyTests
    {
        private const float FloorTop = TestWorld.FloorY;
        private readonly GameEvents _events = new GameEvents();
        private readonly FakeInput _input = new FakeInput();

        // A level with a floor (top at y = 200) and the given objects; the hero stand-in is at heroCenter
        private static LevelManager Level(Vector2 heroCenter, params IGameObject[] objects)
        {
            var level = TestWorld.EmptyLevel(objects);
            level.CurrentLevelObjects.AddRange(TestWorld.Floor(0, 800));
            level.HeroCenter = heroCenter;
            return level;
        }

        private static void Run(LevelManager level, float seconds)
        {
            for (int i = 0; i < (int)(seconds * 60); i++) level.Update(TestWorld.Frame());
        }

        private static Frog FrogOn(LevelManager level, float x) => new Frog(new Vector2(x, FloorTop - 14), level);

        // ===== Bat =====

        [Fact]
        public void Bat_HoversUpAndDownAroundItsStart_AndNeverMovesSideways()
        {
            var bat = new Bat(null, new Vector2(100, 150));

            float minY = 150, maxY = 150;
            for (int i = 0; i < 180; i++) // 3 s: more than one full wave
            {
                bat.Update(TestWorld.Frame());
                minY = Math.Min(minY, bat.Position.Y);
                maxY = Math.Max(maxY, bat.Position.Y);
                Assert.Equal(100, bat.Position.X);
            }

            Assert.Equal(120, minY, 0.5f);
            Assert.Equal(180, maxY, 0.5f);
        }

        // ===== Frog =====

        [Fact]
        public void Frog_PlacedInTheAir_FallsOntoTheFloor()
        {
            var level = Level(new Vector2(-9999, 0));
            var frog = new Frog(new Vector2(100, 40), level);
            level.CurrentLevelObjects.Add(frog);

            Run(level, 1.5f);

            Assert.Equal(FloorTop - 14, frog.Position.Y);
            Assert.False(frog.IsAirborne);
        }

        [Fact]
        public void Frog_WithTheHeroInSight_JumpsTowardsItEveryInterval()
        {
            var level = Level(new Vector2(260, 186));
            var frog = FrogOn(level, 100);
            level.CurrentLevelObjects.Add(frog);

            float minY = frog.Position.Y;
            for (int i = 0; i < (int)((Frog.JumpInterval + 0.5f) * 60); i++)
            {
                level.Update(TestWorld.Frame());
                minY = Math.Min(minY, frog.Position.Y);
            }

            Assert.True(FloorTop - 14 - minY > 40, $"the frog should jump about 59 px high, rose {FloorTop - 14 - minY}");
            Assert.True(frog.Position.X > 130, $"the frog should land to the right of its start, x={frog.Position.X}");
        }

        [Fact]
        public void Frog_JumpsTheOtherWay_WhenTheHeroIsOnItsLeft()
        {
            var level = Level(new Vector2(100, 186));
            var frog = FrogOn(level, 200);
            level.CurrentLevelObjects.Add(frog);

            Run(level, Frog.JumpInterval + 1f);

            Assert.True(frog.Position.X < 170, $"x={frog.Position.X}");
        }

        [Fact]
        public void Frog_WithTheHeroOutOfSight_StaysWhereItIs()
        {
            var level = Level(new Vector2(600, 186));
            var frog = FrogOn(level, 100);
            level.CurrentLevelObjects.Add(frog);

            Run(level, 6f);

            Assert.Equal(100, frog.Position.X);
            Assert.Equal(FloorTop - 14, frog.Position.Y);
        }

        [Fact]
        public void Frog_CrouchesBeforeItJumps()
        {
            var level = Level(new Vector2(200, 186));
            var frog = FrogOn(level, 100);
            level.CurrentLevelObjects.Add(frog);

            Run(level, Frog.JumpInterval - Frog.CrouchTime / 2);

            Assert.True(frog.IsCrouching);
            Assert.False(frog.IsAirborne);
        }

        [Fact]
        public void Frog_StopsAtAWall_InTheAir()
        {
            var wall = new Tile(null, new Rectangle(130, 100, 16, 100));
            var level = Level(new Vector2(260, 186), wall);
            var frog = FrogOn(level, 100); // its right edge is 116: the wall is 14 px away
            level.CurrentLevelObjects.Add(frog);

            Run(level, Frog.JumpInterval * 3);

            Assert.True(frog.Position.X + 16 <= 130 + 1, $"the frog went into the wall, x={frog.Position.X}");
        }

        [Fact]
        public void Frog_UnderALowCeiling_BumpsItsHead_AndLandsAgain()
        {
            var ceiling = new Tile(null, new Rectangle(0, 150, 800, 16)); // 20 px above the frog, it jumps 59 px
            var level = Level(new Vector2(200, 186), ceiling);
            var frog = FrogOn(level, 100);
            level.CurrentLevelObjects.Add(frog);

            float minY = frog.Position.Y;
            for (int i = 0; i < (int)((Frog.JumpInterval + 0.6f) * 60); i++)
            {
                level.Update(TestWorld.Frame());
                minY = Math.Min(minY, frog.Position.Y);
            }

            Assert.Equal(ceiling.Bounds.Bottom, minY);
            Assert.Equal(FloorTop - 14, frog.Position.Y);
            Assert.False(frog.IsAirborne);
        }

        [Fact]
        public void Frog_PublishesFrogJumped_OncePerJump()
        {
            int jumps = 0;
            _events.Subscribe<FrogJumped>(_ => jumps++);
            var level = Level(new Vector2(200, 186));
            var frog = new Frog(new Vector2(100, FloorTop - 14), level, _events);
            level.CurrentLevelObjects.Add(frog);

            Run(level, Frog.JumpInterval + 0.3f);

            Assert.Equal(1, jumps);
        }

        [Fact]
        public void Frog_CanBeStomped_ByTheHero()
        {
            var level = Level(new Vector2(0, 0));
            var frog = FrogOn(level, 100);
            level.CurrentLevelObjects.Add(frog);
            var hero = TestWorld.CreateHero(_input, level, new Vector2(97, 100));

            for (int i = 0; i < 120 && !frog.IsDead; i++)
            {
                hero.Update(TestWorld.Frame());
                level.Update(TestWorld.Frame());
            }

            Assert.True(frog.IsDead);
            Assert.Equal(3, hero.Lives);
        }

        [Fact]
        public void Frog_TouchedFromTheSide_CostsALife()
        {
            var level = Level(new Vector2(0, 0));
            var frog = FrogOn(level, 100);
            level.CurrentLevelObjects.Add(frog);
            var hero = TestWorld.CreateHero(_input, level, new Vector2(80, TestWorld.StandingY));
            _input.Set(1, false);

            for (int i = 0; i < 60 && hero.Lives == 3; i++)
            {
                hero.Update(TestWorld.Frame());
                level.Update(TestWorld.Frame());
            }

            Assert.Equal(2, hero.Lives);
        }

        // ===== Turret =====

        // A turret on the floor at x = 300 with a wall on the given side
        private static (LevelManager level, Turret turret) TurretWithWall(string wallSide, Vector2 heroCenter)
        {
            var objects = new List<IGameObject>();
            if (wallSide == "right") objects.Add(new Tile(null, new Rectangle(316, 184, 16, 16)));
            if (wallSide == "left") objects.Add(new Tile(null, new Rectangle(284, 184, 16, 16)));
            if (wallSide == "both")
            {
                objects.Add(new Tile(null, new Rectangle(316, 184, 16, 16)));
                objects.Add(new Tile(null, new Rectangle(284, 184, 16, 16)));
            }
            var level = Level(heroCenter, objects.ToArray());
            var turret = new Turret(new Vector2(300, 184), level, null);
            level.CurrentLevelObjects.Add(turret);
            return (level, turret);
        }

        [Theory]
        [InlineData("right", -1)]
        [InlineData("left", 1)]
        [InlineData("none", -1)]
        [InlineData("both", -1)]
        public void Turret_FacesAwayFromItsWall(string wallSide, int expected)
        {
            var (level, turret) = TurretWithWall(wallSide, new Vector2(-9999, 0));

            level.Update(TestWorld.Frame());

            Assert.Equal(expected, turret.Direction);
        }

        private static List<Projectile> Shots(LevelManager level) =>
            level.CurrentLevelObjects.OfType<Projectile>().ToList();

        [Fact]
        public void Turret_FiresASlowShot_InItsDirection_AfterTheFirstDelay()
        {
            var (level, turret) = TurretWithWall("right", new Vector2(100, 186));

            Run(level, Turret.FirstShotDelay - 0.2f);
            Assert.DoesNotContain(Shots(level), s => s.IsActive);

            Run(level, 0.4f);
            var shot = Assert.Single(Shots(level), s => s.IsActive);
            float x = shot.Position.X;
            Run(level, 0.5f);

            Assert.True(x < 300, "the shot starts at the muzzle, left of the turret");
            Assert.True(shot.Position.X < x - 40, "the shot flies left");
            Assert.True(shot.Position.X > x - 70, "the shot is slow (110 px/s)");
        }

        [Fact]
        public void Turret_ShotsFlyRight_WhenTheWallIsOnTheLeft()
        {
            var (level, _) = TurretWithWall("left", new Vector2(600, 186));

            Run(level, Turret.FirstShotDelay + 0.2f);
            var shot = Assert.Single(Shots(level), s => s.IsActive);
            float x = shot.Position.X;
            Run(level, 0.5f);

            Assert.True(shot.Position.X > x + 40);
        }

        [Fact]
        public void Turret_DoesNotShoot_WhenTheHeroIsFarAway()
        {
            var (level, _) = TurretWithWall("right", new Vector2(300 + Turret.Range + 100, 186));

            Run(level, 10f);

            Assert.DoesNotContain(Shots(level), s => s.IsActive);
        }

        [Fact]
        public void Shot_Disappears_AtASolidBlock()
        {
            var (level, _) = TurretWithWall("right", new Vector2(100, 186));
            level.CurrentLevelObjects.Add(new Tile(null, new Rectangle(250, 150, 16, 50))); // a wall in the way

            Run(level, Turret.FirstShotDelay + 0.2f);
            var shot = Assert.Single(Shots(level), s => s.IsActive);
            Run(level, 0.7f); // 110 px/s: the muzzle (x = 292) reaches the wall edge (x = 266) within 0.25 s

            Assert.False(shot.IsActive);
        }

        [Fact]
        public void Shot_Disappears_AfterItsRange()
        {
            var (level, _) = TurretWithWall("right", new Vector2(-10, 186));
            Run(level, Turret.FirstShotDelay + 0.1f);
            var shot = Assert.Single(Shots(level), s => s.IsActive);

            Run(level, Projectile.Range / Projectile.Speed - 0.3f);
            Assert.True(shot.IsActive);
            Run(level, 0.5f);

            Assert.False(shot.IsActive);
        }

        [Fact]
        public void Turret_ReusesItsThreeShots_AndAddsNothingToTheLevel()
        {
            var (level, _) = TurretWithWall("right", new Vector2(100, 186));
            level.Update(TestWorld.Frame());
            int objects = level.CurrentLevelObjects.Count;

            Run(level, 30f); // a dozen shots

            Assert.Equal(Turret.PoolSize, Shots(level).Count);
            Assert.Equal(objects, level.CurrentLevelObjects.Count);
        }

        [Fact]
        public void Turret_PublishesTurretFired_ForEveryShot()
        {
            int shots = 0;
            _events.Subscribe<TurretFired>(_ => shots++);
            var level = Level(new Vector2(100, 186), new Tile(null, new Rectangle(316, 184, 16, 16)));
            level.CurrentLevelObjects.Add(new Turret(new Vector2(300, 184), level, _events));

            Run(level, Turret.FirstShotDelay + Turret.FireInterval + 0.2f);

            Assert.Equal(2, shots);
        }

        [Fact]
        public void Shot_HurtsTheHero_PushesItBack_AndIsUsedUp()
        {
            var (level, _) = TurretWithWall("right", new Vector2(0, 0));
            var hero = TestWorld.CreateHero(_input, level, new Vector2(180, TestWorld.StandingY));

            for (int i = 0; i < 400 && hero.Lives == 3; i++)
            {
                hero.Update(TestWorld.Frame());
                level.Update(TestWorld.Frame());
            }

            Assert.Equal(2, hero.Lives);
            Assert.DoesNotContain(Shots(level), s => s.IsActive && s.Bounds.Intersects(hero.Bounds));

            // The shot came from the right (the turret fires left), so the knockback goes left
            float hitX = hero.Position.X;
            for (int i = 0; i < 10; i++)
            {
                hero.Update(TestWorld.Frame());
                level.Update(TestWorld.Frame());
            }
            Assert.True(hero.Position.X < hitX - 5, $"knocked towards the turret: x {hitX} -> {hero.Position.X}");
        }

        [Fact]
        public void Frog_StopsAtAWall_OnItsLeft_WithoutOverlappingIt()
        {
            var wall = new Tile(null, new Rectangle(54, 100, 16, 100)); // right edge at x = 70
            var level = Level(new Vector2(0, 186), wall);
            var frog = FrogOn(level, 84.6f); // fractional on purpose: (int) and Round differ at the wall
            level.CurrentLevelObjects.Add(frog);

            Run(level, Frog.JumpInterval * 3);

            Assert.True(frog.Bounds.Left >= 70, $"the frog went into the wall, bounds x={frog.Bounds.X}");
            Assert.Equal(FloorTop - 14, frog.Position.Y);
        }

        [Fact]
        public void Turret_CanBeStomped_ByTheHero()
        {
            var (level, turret) = TurretWithWall("none", new Vector2(0, 0));
            var hero = TestWorld.CreateHero(_input, level, new Vector2(297, 100));

            for (int i = 0; i < 120 && !turret.IsDead; i++)
            {
                hero.Update(TestWorld.Frame());
                level.Update(TestWorld.Frame());
            }

            Assert.True(turret.IsDead);
            Assert.Equal(3, hero.Lives);
        }

        // ===== Map characters =====

        [Fact]
        public void MapCharacters_G_And_T_CreateAFrogAndATurret()
        {
            var map = new[]
            {
                "P..G..T..D",
                "##########",
            };
            var level = TestWorld.CreateLevelManager(null, map);

            Assert.Single(level.CurrentLevelObjects.OfType<Frog>());
            Assert.Single(level.CurrentLevelObjects.OfType<Turret>());
        }
    }
}
