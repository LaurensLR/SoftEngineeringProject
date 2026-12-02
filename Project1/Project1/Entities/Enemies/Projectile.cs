using CherryCollector.Core;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.Enemies
{
    /// <summary>
    ///   Projectile CLASS - ONE SHOT OF A TURRET
    ///   PURPOSE:
    ///   A small slow ball. It flies in a straight line, hurts the hero on touch (the hero
    ///   treats it like an enemy: one life and a knockback away from the shot) and is gone
    ///   when it touches a solid block or has flown 320 px. It cannot be stomped.
    ///   OBJECT POOL:
    ///   A turret makes a few projectiles once and reuses them: Fire() activates one, and
    ///   hitting something sets IsActive back to false. An inactive projectile has no bounds
    ///   (it cannot collide) and draws nothing, so nothing is created or removed in the frame loop.
    ///   DESIGN PATTERNS APPLIED:
    ///   [OBJECT POOL PATTERN] Reused instead of created per shot.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only flying, ending and its look. Who fires it and when is the Turret.
    ///   [D] Reads walls through IWorldQuery.
    /// </summary>
    public class Projectile : IGameObject
    {
        public const int Size = 8;
        public const float Speed = 110f;   // px/s: slow enough to see and jump over
        public const float Range = 320f;   // px

        private static readonly Color Core = new Color(255, 150, 40);
        private static readonly Color Rim = new Color(190, 50, 30);
        private static readonly Color Spark = new Color(255, 230, 150);

        private readonly IWorldQuery _world;
        private Vector2 _velocity;
        private float _travelled;
        private bool _spent; // touched the hero: ends at the next update

        public Vector2 Position { get; private set; }

        /// <summary>True while the shot is in flight.</summary>
        public bool IsActive { get; private set; }

        /// <summary>Empty while inactive, so nothing can collide with a parked shot.</summary>
        public Rectangle Bounds => IsActive ? new Rectangle((int)Position.X, (int)Position.Y, Size, Size) : Rectangle.Empty;
        public CollisionType CollisionType => CollisionType.Enemy;

        public Projectile(IWorldQuery world)
        {
            _world = world;
        }

        /// <summary>Starts a flight from the given top-left position; direction is -1 (left) or 1 (right).</summary>
        public void Fire(Vector2 position, int direction)
        {
            Position = position;
            _velocity = new Vector2(direction * Speed, 0);
            _travelled = 0;
            _spent = false;
            IsActive = true;
        }

        public void Update(GameTime gameTime)
        {
            if (!IsActive) return;
            if (_spent)
            {
                IsActive = false;
                return;
            }

            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Position += _velocity * dt;
            _travelled += System.Math.Abs(_velocity.X) * dt;

            if (_travelled >= Range || _world.IsSolidAt(Bounds)) IsActive = false;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            if (!IsActive || _spent) return;

            var area = Bounds;
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 1, area.Y, 6, 8), Rim);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X, area.Y + 1, 8, 6), Rim);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 1, area.Y + 1, 6, 6), Core);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 2, area.Y + 2, 2, 2), Spark);
        }

        public void OnCollision(IGameObject other)
        {
            // The hero was hit (or was in its safe moment after a hit): the shot is used up.
            // It keeps its bounds until its next update, because CollisionManager tells the
            // shot first and the hero then needs the shot's center for the knockback direction.
            if (other.CollisionType == CollisionType.Hero) _spent = true;
        }
    }
}
