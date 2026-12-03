using Microsoft.Xna.Framework;
using System;

namespace CherryCollector.Graphics
{
    /// <summary>
    ///   SquashStretch CLASS - CARTOON SCALE OF THE HERO AT JUMP AND LANDING
    ///   PURPOSE:
    ///   Gives the hero a bit of rubber: taller and thinner when a jump starts, shorter and
    ///   wider when landing, then eased back to normal size. It only produces a draw scale;
    ///   the collision box, physics and sprite frames are not touched (and there is still no
    ///   jump animation, see the decisions in BACKLOG.md).
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only the scale maths: no sprite, input or events. Hero calls Jump() and Land()
    ///       when it publishes HeroJumped and HeroLanded, and uses Scale when drawing.
    /// </summary>
    public class SquashStretch
    {
        private const float EaseSpeed = 14f; // per second: higher returns to normal faster

        private static readonly Vector2 JumpScale = new Vector2(0.75f, 1.3f);
        private static readonly Vector2 LandScale = new Vector2(1.35f, 0.65f);

        /// <summary>Width and height factor to draw with. (1, 1) is normal.</summary>
        public Vector2 Scale { get; private set; } = Vector2.One;

        /// <summary>The jump starts: stretch.</summary>
        public void Jump() => Scale = JumpScale;

        /// <summary>The feet touch the ground: squash.</summary>
        public void Land() => Scale = LandScale;

        /// <summary>Back to normal size at once (respawn).</summary>
        public void Reset() => Scale = Vector2.One;

        /// <summary>Eases the scale back to (1, 1); the speed does not depend on the frame rate.</summary>
        public void Update(float deltaSeconds)
        {
            float blend = 1f - (float)Math.Exp(-EaseSpeed * deltaSeconds);
            Scale = Vector2.Lerp(Scale, Vector2.One, blend);
        }
    }
}
