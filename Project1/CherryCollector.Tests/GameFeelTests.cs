using CherryCollector.Entities.World;
using CherryCollector.Graphics;
using CherryCollector.Levels;
using CherryCollector.Systems;
using CherryCollector.Systems.Input;
using CherryCollector.UI;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    /// <summary>The small "juice" features: settings, mute key, squash and stretch, cherry bob, door look, hearts.</summary>
    public class GameFeelTests
    {
        [Fact]
        public void Settings_VolumesStartAudible_AndAreClampedToZeroToOne()
        {
            var settings = new GameSettings();
            Assert.InRange(settings.MusicVolume, 0.1f, 1f);
            Assert.InRange(settings.SfxVolume, 0.1f, 1f);
            Assert.False(settings.Muted);
            Assert.False(settings.ReduceMotion);

            settings.MusicVolume = 3f;
            settings.SfxVolume = -1f;

            Assert.Equal(1f, settings.MusicVolume);
            Assert.Equal(0f, settings.SfxVolume);
        }

        [Fact]
        public void MutePressed_FromEitherDevice_SurvivesCombining()
        {
            var keyboard = new InputState(MutePressed: true);
            var pad = new InputState(MoveX: 1);

            Assert.True(keyboard.CombineWith(pad).MutePressed);
            Assert.True(pad.CombineWith(keyboard).MutePressed);
            Assert.False(pad.CombineWith(pad).MutePressed);
        }

        [Fact]
        public void MuteKey_IsM_ByDefault()
        {
            Assert.Equal(new[] { Microsoft.Xna.Framework.Input.Keys.M }, InputBindings.Default.Mute);
        }

        [Fact]
        public void Squash_JumpStretchesTall_LandingSquashesWide()
        {
            var squash = new SquashStretch();
            Assert.Equal(Vector2.One, squash.Scale);

            squash.Jump();
            Assert.True(squash.Scale.Y > 1f && squash.Scale.X < 1f);

            squash.Land();
            Assert.True(squash.Scale.Y < 1f && squash.Scale.X > 1f);
        }

        [Fact]
        public void Squash_EasesBackToNormalSize()
        {
            var squash = new SquashStretch();
            squash.Land();
            float before = squash.Scale.Y;

            squash.Update(TestWorld.Dt);
            Assert.True(squash.Scale.Y > before, "moves back towards 1");
            Assert.True(squash.Scale.Y < 1f, "but not in one frame");

            for (int i = 0; i < 60; i++) squash.Update(TestWorld.Dt);
            Assert.Equal(1f, squash.Scale.Y, 2);
            Assert.Equal(1f, squash.Scale.X, 2);
        }

        [Fact]
        public void Squash_Reset_GoesBackToNormalAtOnce()
        {
            var squash = new SquashStretch();
            squash.Jump();

            squash.Reset();

            Assert.Equal(Vector2.One, squash.Scale);
        }

        [Fact]
        public void Cherry_Bobs_ButItsCollisionBoxStaysPut()
        {
            var cherry = new Cherry(null, new Vector2(100, 100));
            var bounds = cherry.Bounds;
            var offsets = new HashSet<float>();

            for (int i = 0; i < 120; i++)
            {
                cherry.Update(TestWorld.Frame());
                offsets.Add(cherry.BobOffset);
                Assert.InRange(cherry.BobOffset, -2f, 2f);
            }

            Assert.True(offsets.Count > 1, "the cherry moves");
            Assert.Equal(bounds, cherry.Bounds);
        }

        [Fact]
        public void Door_IsLockedUntilTheLastCherryIsTaken()
        {
            var level = TestWorld.CreateLevelManager(); // level 1 has one cherry and one door
            var door = level.CurrentLevelObjects.OfType<Door>().Single();
            var cherry = level.CurrentLevelObjects.OfType<Cherry>().Single();
            Assert.False(door.IsOpen);

            level.Update(TestWorld.Frame());
            Assert.False(door.IsOpen, "still locked while a cherry is left");

            cherry.OnCollision(new StubHero());
            level.Update(TestWorld.Frame());

            Assert.True(door.IsOpen, "opens in the same frame the last cherry is gone");
        }

        [Fact]
        public void Door_OfTheNextLevel_StartsLocked()
        {
            var level = TestWorld.CreateLevelManager();
            level.NextLevel(); // level 2 has two cherries

            Assert.False(level.CurrentLevelObjects.OfType<Door>().Single().IsOpen);
        }

        [Fact]
        public void Door_InALevelWithoutCherries_StartsOpen()
        {
            var level = new LevelManager(TestWorld.Factory(), new InMemoryLevelRepository(new[] { "P..D", "####" }));

            Assert.True(level.CurrentLevelObjects.OfType<Door>().Single().IsOpen);
        }

        [Fact]
        public void HeartIcon_IsARectangularSymmetricBitmap_ThatEndsInAPoint()
        {
            var pattern = HeartIcon.Pattern;

            Assert.All(pattern, row => Assert.Equal(pattern[0].Length, row.Length));
            Assert.All(pattern, row => Assert.Equal(row, new string(row.Reverse().ToArray())));
            Assert.Equal(1, pattern[^1].Count(c => c == '#'));
            Assert.True(pattern[1].Count(c => c == '#') > pattern[0].Count(c => c == '#'));
        }
    }
}
