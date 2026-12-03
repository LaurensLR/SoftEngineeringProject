using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.UI
{
    /// <summary>
    ///   ScreenFade CLASS - A FADE TO BLACK AND BACK
    ///   PURPOSE:
    ///   The timer and the black overlay of one fade. The first half of the duration goes
    ///   from clear to black, the second half from black back to clear. TransitionState uses
    ///   it between two states and PlayingState between two levels; what happens at the
    ///   black middle is up to them (Update returns true once, on the frame it gets there).
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only the fade timing and drawing the overlay; no state or level knowledge.
    /// </summary>
    public class ScreenFade
    {
        private readonly float _duration;
        private bool _middleReached;

        /// <param name="duration">Total seconds, fade out and fade in together; 0 = no fade at all.</param>
        public ScreenFade(float duration)
        {
            _duration = Math.Max(0f, duration);
        }

        /// <summary>Seconds since the fade started.</summary>
        public float Elapsed { get; private set; }

        /// <summary>True in the first half, while the screen goes dark.</summary>
        public bool IsFadingOut => Elapsed < _duration / 2f;

        /// <summary>True once the whole duration has passed.</summary>
        public bool IsDone => Elapsed >= _duration;

        /// <summary>How black the screen is, 0 (clear) to 1 (black in the middle of the fade).</summary>
        public float Alpha
        {
            get
            {
                float half = _duration / 2f;
                if (half <= 0f) return 0f;
                float distanceFromMiddle = Math.Abs(Elapsed - half);
                return MathHelper.Clamp(1f - distanceFromMiddle / half, 0f, 1f);
            }
        }

        /// <summary>Moves the fade on. Returns true once: on the update that reaches the black middle.</summary>
        public bool Update(float deltaSeconds)
        {
            Elapsed += deltaSeconds;
            if (_middleReached || IsFadingOut) return false;

            _middleReached = true;
            return true;
        }

        /// <summary>Draws the black overlay over the whole virtual screen (800x480).</summary>
        public void Draw(SpriteBatch spriteBatch)
        {
            if (Alpha <= 0f) return;
            PixelTexture.Fill(spriteBatch, new Rectangle(0, 0, 800, 480), Color.Black * Alpha);
        }
    }
}
