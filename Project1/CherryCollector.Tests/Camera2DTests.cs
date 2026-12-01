using CherryCollector.Systems;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    public class Camera2DTests
    {
        private const int ViewW = 800, ViewH = 480;

        [Fact]
        public void Clamp_InsideTheLevel_KeepsThePosition()
        {
            var result = Camera2D.ClampPosition(new Vector2(300, 100), ViewW, ViewH, 1440, 800);

            Assert.Equal(new Vector2(300, 100), result);
        }

        [Fact]
        public void Clamp_StopsAtTheLevelEdges()
        {
            Assert.Equal(new Vector2(0, 0), Camera2D.ClampPosition(new Vector2(-50, -20), ViewW, ViewH, 1440, 800));
            Assert.Equal(new Vector2(640, 320), Camera2D.ClampPosition(new Vector2(2000, 2000), ViewW, ViewH, 1440, 800));
        }

        [Fact]
        public void Clamp_LevelSmallerThanView_IsCentered()
        {
            var result = Camera2D.ClampPosition(new Vector2(500, 500), ViewW, ViewH, 400, 480);

            Assert.Equal(new Vector2(-200, 0), result);
        }

        [Fact]
        public void Snap_CentersOnTheTarget_ThenClamps()
        {
            var camera = new Camera2D(ViewW, ViewH);
            camera.SetLevelSize(1440, 480);

            camera.Snap(new Vector2(700, 240));
            Assert.Equal(new Vector2(300, 0), camera.Position);

            camera.Snap(new Vector2(10, 240));
            Assert.Equal(new Vector2(0, 0), camera.Position);

            camera.Snap(new Vector2(1430, 240));
            Assert.Equal(new Vector2(640, 0), camera.Position);
        }

        [Fact]
        public void Follow_MovesTowardsTheTarget_WithoutOvershooting()
        {
            var camera = new Camera2D(ViewW, ViewH);
            camera.SetLevelSize(1440, 480);
            camera.Snap(new Vector2(400, 240));
            var target = new Vector2(1000, 240); // wanted camera x = 600

            float previous = camera.Position.X;
            for (int i = 0; i < 300; i++)
            {
                camera.Follow(target, TestWorld.Dt);
                Assert.InRange(camera.Position.X, previous, 600f);
                previous = camera.Position.X;
            }

            Assert.Equal(600f, camera.Position.X, 1);
        }

        [Fact]
        public void Follow_IsSmooth_NotAJump()
        {
            var camera = new Camera2D(ViewW, ViewH);
            camera.SetLevelSize(1440, 480);
            camera.Snap(new Vector2(400, 240));

            camera.Follow(new Vector2(1000, 240), TestWorld.Dt);

            Assert.InRange(camera.Position.X, 1f, 599f);
        }

        [Fact]
        public void GetMatrix_MovesTheLevelOppositeToTheCamera()
        {
            var camera = new Camera2D(ViewW, ViewH);
            camera.SetLevelSize(1440, 480);
            camera.Snap(new Vector2(700, 240)); // camera x = 300

            Assert.Equal(new Vector2(100, 50), Vector2.Transform(new Vector2(400, 50), camera.GetMatrix()));
        }
    }
}
