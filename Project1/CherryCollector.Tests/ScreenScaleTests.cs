using CherryCollector.Systems;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    public class ScreenScaleTests
    {
        [Fact]
        public void SameAspectRatio_ScalesWithoutOffset()
        {
            var matrix = ScreenScale.CreateMatrix(1600, 960, 800, 480);

            Assert.Equal(new Vector2(1600, 960), Vector2.Transform(new Vector2(800, 480), matrix));
            Assert.Equal(Vector2.Zero, Vector2.Transform(Vector2.Zero, matrix));
        }

        [Fact]
        public void WiderScreen_IsLetterboxedAndCentered()
        {
            // 1920x1080 is wider than 800x480: scale 2.25, the 1800 px wide picture sits 60 px from each side
            var matrix = ScreenScale.CreateMatrix(1920, 1080, 800, 480);

            var topLeft = Vector2.Transform(Vector2.Zero, matrix);
            var bottomRight = Vector2.Transform(new Vector2(800, 480), matrix);

            Assert.Equal(60f, topLeft.X, 3);
            Assert.Equal(0f, topLeft.Y, 3);
            Assert.Equal(1860f, bottomRight.X, 3);
            Assert.Equal(1080f, bottomRight.Y, 3);
        }

        [Fact]
        public void MatrixFollowsTheBackBufferSize_WhenTogglingWindowedAndFullscreen()
        {
            var windowed = ScreenScale.CreateMatrix(1280, 720, 800, 480);
            var fullscreen = ScreenScale.CreateMatrix(2560, 1440, 800, 480);

            Assert.NotEqual(windowed, fullscreen);
            Assert.Equal(new Vector2(2480, 1440), Vector2.Transform(new Vector2(800, 480), fullscreen)); // scale 3, 80 px side bars
            Assert.Equal(new Vector2(1240, 720), Vector2.Transform(new Vector2(800, 480), windowed)); // scale 1.5, 40 px side bars
        }
    }

    public class GameSettingsTests
    {
        [Fact]
        public void MaxLives_IsThreeNormally_AndOneInHardcore()
        {
            var settings = new GameSettings();
            Assert.Equal(3, settings.MaxLives);

            settings.Hardcore = true;
            Assert.Equal(1, settings.MaxLives);
        }
    }
}
