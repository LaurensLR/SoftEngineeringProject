using Microsoft.Xna.Framework;
using System;

namespace CherryCollector.Systems
{
    /// <summary>
    ///   Camera2D CLASS - SCROLLING VIEW OF THE LEVEL
    ///   PURPOSE:
    ///   Decides which part of the level is visible. The view is the size of the virtual
    ///   screen (800x480). The camera follows a target (the hero) with a smooth lerp and
    ///   is clamped so it never shows anything outside the level.
    ///   LEVEL SMALLER THAN THE SCREEN:
    ///   On an axis where the level is smaller than the view, the level is centered
    ///   (black bars on both sides) instead of scrolling.
    ///   DRAWING:
    ///   GetMatrix() is the world transform. The game draws the level with
    ///   GetMatrix() * screen scale matrix and the HUD with the screen scale matrix only,
    ///   so the HUD stays fixed on screen.
    ///   SCREEN SHAKE:
    ///   Shake(amount) adds trauma (0 to 1). While there is trauma the picture is moved by a
    ///   random offset of up to MaxShakeOffset pixels times trauma squared, and UpdateShake
    ///   lets the trauma fade out linearly. GameSettings.ReduceMotion turns it off. The shake
    ///   only moves the drawn picture (GetMatrix); Position stays where the hero is.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only camera maths; no input, drawing or level knowledge. The level size is
    ///       given with SetLevelSize, so the camera works for any level. Who causes a shake
    ///       is decided outside (Game1 listens to the event bus).
    /// </summary>
    public class Camera2D
    {
        /// <summary>How fast the camera catches up (per second). Higher is snappier.</summary>
        private const float Smoothing = 6f;

        /// <summary>Shake strength for losing a life or dying.</summary>
        public const float BigShake = 0.6f;

        /// <summary>Shake strength for stomping an enemy.</summary>
        public const float SmallShake = 0.25f;

        private const float MaxShakeOffset = 10f;   // pixels at full trauma
        private const float TraumaDecayPerSecond = 1.8f;

        private readonly int _viewWidth;
        private readonly int _viewHeight;
        private readonly GameSettings _settings;
        private readonly Random _random = new Random(7); // fixed seed: the same hit shakes the same way
        private int _levelWidth;
        private int _levelHeight;

        /// <summary>Top-left corner of the visible area, in level pixels.</summary>
        public Vector2 Position { get; private set; }

        /// <summary>Remaining shake, 0 (still) to 1 (strongest).</summary>
        public float Trauma { get; private set; }

        /// <summary>Extra offset of the picture this frame because of the shake, in pixels.</summary>
        public Vector2 ShakeOffset { get; private set; }

        /// <param name="settings">Read for ReduceMotion; null = shake always allowed.</param>
        public Camera2D(int viewWidth, int viewHeight, GameSettings settings = null)
        {
            _viewWidth = viewWidth;
            _viewHeight = viewHeight;
            _settings = settings;
            _levelWidth = viewWidth;
            _levelHeight = viewHeight;
        }

        /// <summary>Adds shake (0 to 1, the total never goes above 1). Does nothing with ReduceMotion on.</summary>
        public void Shake(float amount)
        {
            if (_settings != null && _settings.ReduceMotion) return;
            Trauma = MathHelper.Clamp(Trauma + amount, 0f, 1f);
        }

        /// <summary>Fades the shake and picks this frame's offset. Call once per frame.</summary>
        public void UpdateShake(float deltaSeconds)
        {
            Trauma = Math.Max(0f, Trauma - TraumaDecayPerSecond * deltaSeconds);

            float strength = Trauma * Trauma * MaxShakeOffset;
            ShakeOffset = strength <= 0f
                ? Vector2.Zero
                : new Vector2((_random.NextSingle() * 2f - 1f) * strength, (_random.NextSingle() * 2f - 1f) * strength);
        }

        private void StopShake()
        {
            Trauma = 0f;
            ShakeOffset = Vector2.Zero;
        }

        /// <summary>Sets the area the camera may show (the level size in pixels).</summary>
        public void SetLevelSize(int width, int height)
        {
            _levelWidth = width;
            _levelHeight = height;
        }

        /// <summary>Jumps to the target without smoothing (new level, respawn). Also stops any shake.</summary>
        public void Snap(Vector2 target)
        {
            StopShake();
            Position = ClampPosition(target - new Vector2(_viewWidth, _viewHeight) / 2f,
                _viewWidth, _viewHeight, _levelWidth, _levelHeight);
        }

        /// <summary>Moves towards the target; the speed does not depend on the frame rate.</summary>
        public void Follow(Vector2 target, float deltaSeconds)
        {
            Vector2 wanted = ClampPosition(target - new Vector2(_viewWidth, _viewHeight) / 2f,
                _viewWidth, _viewHeight, _levelWidth, _levelHeight);
            float blend = 1f - (float)Math.Exp(-Smoothing * deltaSeconds);
            Position = Vector2.Lerp(Position, wanted, blend);
        }

        /// <summary>Level to screen transform, including the shake (whole pixels, so sprites don't shimmer).</summary>
        public Matrix GetMatrix()
        {
            return Matrix.CreateTranslation(
                -(float)Math.Round(Position.X + ShakeOffset.X),
                -(float)Math.Round(Position.Y + ShakeOffset.Y),
                0f);
        }

        /// <summary>
        /// Keeps a view of the given size inside the level. Per axis: a level bigger than
        /// the view limits the top-left to [0, level - view]; a smaller level is centered
        /// (the result is then negative).
        /// </summary>
        public static Vector2 ClampPosition(Vector2 topLeft, int viewWidth, int viewHeight, int levelWidth, int levelHeight)
        {
            return new Vector2(
                ClampAxis(topLeft.X, viewWidth, levelWidth),
                ClampAxis(topLeft.Y, viewHeight, levelHeight));
        }

        private static float ClampAxis(float value, int view, int level)
        {
            if (level <= view) return (level - view) / 2f;
            return MathHelper.Clamp(value, 0f, level - view);
        }
    }
}
