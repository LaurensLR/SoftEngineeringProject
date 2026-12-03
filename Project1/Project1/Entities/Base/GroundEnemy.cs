using CherryCollector.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.Base
{
    /// <summary>
    ///   GroundEnemy CLASS - ABSTRACT BASE FOR ENEMIES THAT STAND ON THE FLOOR
    ///   PURPOSE:
    ///   The shared gravity of the Snail and the Frog. An enemy that is not standing on a
    ///   block falls until it lands flush on the nearest floor; one that is thrown up (the
    ///   Frog's jump) rises until it hits a ceiling, then falls. It reads the level through
    ///   the injected IWorldQuery, so LevelManager updates it like any other object.
    ///   DESIGN PATTERNS APPLIED:
    ///   [TEMPLATE METHOD PATTERN]
    ///   Enemy fixes the shape of an enemy (Draw, Kill, collision type); GroundEnemy adds the
    ///   fixed physics steps (ApplyGravity, MoveHorizontally). A subclass only supplies its
    ///   own Update with the behaviour (patrol, jump) and its Bounds.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only the falling, landing and wall-stopping. What the enemy wants to do is its subclass.
    ///   [D] Depends on IWorldQuery, so tests can use a small level of blocks.
    /// </summary>
    public abstract class GroundEnemy : Enemy
    {
        private const float Gravity = 1500f;
        private const float MaxFallSpeed = 600f;
        private const float FallOutDepth = 1520f; // an enemy this far below the level is removed

        protected readonly IWorldQuery World;

        /// <summary>Vertical speed in pixels per second: negative is up. A subclass sets it to throw the enemy up.</summary>
        protected float VelocityY;

        protected GroundEnemy(Texture2D texture, Vector2 position, IWorldQuery world) : base(texture, position)
        {
            World = world;
        }

        /// <summary>Applies one frame of gravity. Lands flush on the first block below.
        /// Returns true while standing on one; false while rising or falling.</summary>
        protected bool ApplyGravity(float dt)
        {
            VelocityY = System.Math.Min(VelocityY + Gravity * dt, MaxFallSpeed);

            float bottom = Position.Y + Bounds.Height;
            float newY = Position.Y + VelocityY * dt;

            // Rounding up detects contact exactly (tile edges are whole pixels)
            var future = new Rectangle((int)Position.X, (int)System.Math.Ceiling(newY), Bounds.Width, Bounds.Height);

            float? floorTop = null;
            float? ceilingBottom = null;
            foreach (var block in World.SolidBlocksIn(future))
            {
                if (block.Top >= bottom - 0.01f)
                {
                    if (floorTop == null || block.Top < floorTop) floorTop = block.Top;
                }
                else if (VelocityY < 0 && block.Bottom <= Position.Y + 0.01f)
                {
                    if (ceilingBottom == null || block.Bottom > ceilingBottom) ceilingBottom = block.Bottom;
                }
            }

            if (floorTop != null)
            {
                Position = new Vector2(Position.X, floorTop.Value - Bounds.Height);
                VelocityY = 0;
                return true;
            }

            if (ceilingBottom != null)
            {
                Position = new Vector2(Position.X, ceilingBottom.Value); // bumped its head: falls from here
                VelocityY = 0;
                return false;
            }

            Position = new Vector2(Position.X, newY);
            if (Position.Y > World.LevelHeight + FallOutDepth) Kill();
            return false;
        }

        /// <summary>Moves sideways by dx pixels, but not into a wall. Returns false when a wall stopped it.</summary>
        protected bool MoveHorizontally(float dx)
        {
            float newX = Position.X + dx;
            // Truncated like Bounds, so the checked area is the one the enemy will really have
            var future = new Rectangle((int)newX, (int)Position.Y, Bounds.Width, Bounds.Height);
            if (World.IsSolidAt(future)) return false;

            Position = new Vector2(newX, Position.Y);
            return true;
        }
    }
}
