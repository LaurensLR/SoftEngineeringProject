using CherryCollector.Core;
using CherryCollector.Entities.Base;
using CherryCollector.Systems.Events;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.Enemies
{
    /// <summary>
    ///   Turret CLASS - THE ENEMY THAT SHOOTS
    ///   PURPOSE:
    ///   A turret (map character 'T') stands still on its tile and fires a slow Projectile
    ///   every 2.5 seconds in one direction, while the hero is within 30 tiles sideways. Its
    ///   first shot comes 1 s after the hero comes in range. It is stomped like every Enemy
    ///   (the hero bounces off the top); shots that are already in the air keep flying.
    ///   WHICH WAY IT FACES (decided once, on the first update):
    ///   Away from a wall it is built against. A solid block on its left side only: it fires
    ///   right. A block on its right side, no wall, or walls on both sides: it fires left.
    ///   To fire right in the open, put a '#' next to its left side.
    ///   SHOTS WITHOUT ALLOCATION:
    ///   It owns a pool of three projectiles. They are added to the level once (by the first
    ///   update, through IWorldQuery.Spawn, because the level is not complete while its objects
    ///   are made) and then reused; a fire with no free projectile is skipped.
    ///   DESIGN PATTERNS APPLIED:
    ///   [TEMPLATE METHOD PATTERN - Override] Provides Update and Draw on top of Enemy.
    ///   [OBJECT POOL PATTERN] See Projectile.
    ///   [OBSERVER PATTERN] Publishes TurretFired for the sound.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only the rhythm, the facing and its look. Flying is Projectile.
    ///   [D] Depends on IWorldQuery and IEventBus.
    /// </summary>
    public class Turret : Enemy
    {
        public const float FireInterval = 2.5f;   // seconds between shots
        public const float FirstShotDelay = 1.0f; // after the hero comes in range
        public const float Range = 480f;          // hero within this many px sideways: the turret shoots
        public const int PoolSize = 3;

        private static readonly Color Base = new Color(80, 80, 95);
        private static readonly Color BaseLight = new Color(125, 125, 140);
        private static readonly Color Barrel = new Color(50, 50, 60);
        private static readonly Color Eye = new Color(255, 80, 60);

        private readonly IWorldQuery _world;
        private readonly IEventBus _events;
        private readonly Projectile[] _pool = new Projectile[PoolSize];
        private bool _started;
        private float _timer = FireInterval - FirstShotDelay;

        /// <summary>-1 fires left, 1 fires right. Known after the first Update.</summary>
        public int Direction { get; private set; } = -1;

        public override Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, 16, 16);

        public Turret(Vector2 position, IWorldQuery world, IEventBus events = null) : base(null, position)
        {
            _world = world;
            _events = events;
        }

        public override void Update(GameTime gameTime)
        {
            if (!_started) Start();

            if (System.Math.Abs(_world.HeroCenter.X - Bounds.Center.X) > Range)
            {
                _timer = FireInterval - FirstShotDelay; // out of range: the next approach starts with a pause
                return;
            }

            _timer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_timer >= FireInterval)
            {
                _timer = 0;
                Fire();
            }
        }

        // Faces away from a wall and adds the pooled shots to the level
        private void Start()
        {
            _started = true;

            bool wallLeft = _world.IsSolidAt(new Rectangle(Bounds.Left - 2, Bounds.Top + 4, 2, 8));
            bool wallRight = _world.IsSolidAt(new Rectangle(Bounds.Right, Bounds.Top + 4, 2, 8));
            Direction = wallLeft && !wallRight ? 1 : -1;

            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i] = new Projectile(_world);
                _world.Spawn(_pool[i]);
            }
        }

        private void Fire()
        {
            foreach (var shot in _pool)
            {
                if (shot.IsActive) continue;

                int x = Direction > 0 ? Bounds.Right : Bounds.Left - Projectile.Size;
                var from = new Vector2(x, Bounds.Top + (Bounds.Height - Projectile.Size) / 2);
                shot.Fire(from, Direction);
                _events?.Publish(new TurretFired(from));
                return;
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (IsDead) return;

            var area = Bounds;
            bool right = Direction > 0;

            // Barrel on the firing side, a base, a red eye that looks the same way
            PixelTexture.Fill(spriteBatch, new Rectangle(right ? area.X + 8 : area.X, area.Y + 5, 8, 6), Barrel);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 3, area.Y + 3, 10, 13), Base);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 3, area.Y + 3, 10, 2), BaseLight);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 1, area.Bottom - 3, 14, 3), Base);
            PixelTexture.Fill(spriteBatch, new Rectangle(right ? area.X + 8 : area.X + 4, area.Y + 6, 4, 4), Eye);
        }
    }
}
