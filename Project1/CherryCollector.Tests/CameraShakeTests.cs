using CherryCollector.Systems;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    public class CameraShakeTests
    {
        private const float Dt = 1f / 60f;

        [Fact]
        public void Shake_MovesThePicture_ThenDecaysToStillness()
        {
            var camera = new Camera2D(800, 480);
            camera.Shake(Camera2D.BigShake);
            camera.UpdateShake(Dt);
            Assert.True(camera.Trauma > 0f);

            for (int i = 0; i < 120; i++) camera.UpdateShake(Dt); // two seconds

            Assert.Equal(0f, camera.Trauma);
            Assert.Equal(Vector2.Zero, camera.ShakeOffset);
        }

        [Fact]
        public void Shake_DecaysOverTime_SoTheOffsetShrinks()
        {
            var camera = new Camera2D(800, 480);
            camera.Shake(1f);

            float start = MaxOffsetOver(camera, 10);
            for (int i = 0; i < 30; i++) camera.UpdateShake(Dt);
            float later = MaxOffsetOver(camera, 10);

            Assert.True(later < start, $"start {start}, later {later}");
        }

        [Fact]
        public void Shake_BigIsStrongerThanSmall()
        {
            var big = new Camera2D(800, 480);
            var small = new Camera2D(800, 480);
            big.Shake(Camera2D.BigShake);
            small.Shake(Camera2D.SmallShake);

            Assert.True(MaxOffsetOver(big, 10) > MaxOffsetOver(small, 10));
        }

        [Fact]
        public void Trauma_NeverGoesAboveOne()
        {
            var camera = new Camera2D(800, 480);

            camera.Shake(0.8f);
            camera.Shake(0.8f);

            Assert.Equal(1f, camera.Trauma);
        }

        [Fact]
        public void ReduceMotion_TurnsTheShakeOff()
        {
            var settings = new GameSettings { ReduceMotion = true };
            var camera = new Camera2D(800, 480, settings);

            camera.Shake(1f);
            camera.UpdateShake(Dt);

            Assert.Equal(0f, camera.Trauma);
            Assert.Equal(Vector2.Zero, camera.ShakeOffset);
        }

        [Fact]
        public void Shake_MovesTheMatrixButNotThePosition()
        {
            var camera = new Camera2D(800, 480);
            camera.SetLevelSize(1600, 960);
            camera.Snap(new Vector2(800, 480));
            var still = camera.GetMatrix();
            var position = camera.Position;

            camera.Shake(1f);
            camera.UpdateShake(0f);

            Assert.Equal(position, camera.Position);
            Assert.NotEqual(still, camera.GetMatrix());
        }

        [Fact]
        public void Snap_StopsTheShake()
        {
            var camera = new Camera2D(800, 480);
            camera.Shake(1f);
            camera.UpdateShake(Dt);

            camera.Snap(new Vector2(400, 240));

            Assert.Equal(0f, camera.Trauma);
            Assert.Equal(Vector2.Zero, camera.ShakeOffset);
        }

        // The biggest offset seen over a few frames (the offset is random, so look at several)
        private static float MaxOffsetOver(Camera2D camera, int frames)
        {
            float max = 0;
            for (int i = 0; i < frames; i++)
            {
                camera.UpdateShake(0f); // a new random offset without decay
                max = Math.Max(max, Math.Max(Math.Abs(camera.ShakeOffset.X), Math.Abs(camera.ShakeOffset.Y)));
            }
            return max;
        }
    }
}
