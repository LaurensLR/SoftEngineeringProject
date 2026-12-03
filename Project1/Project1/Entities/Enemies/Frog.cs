using CherryCollector.Entities.Base;
using CherryCollector.Core;
using CherryCollector.Systems.Events;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.Enemies
{
    /// <summary>
    ///   Frog CLASS - THE ENEMY THAT JUMPS TOWARDS THE HERO
    ///   PURPOSE:
    ///   A frog (map character 'G') sits on the floor. Every 1.8 seconds, when the hero is
    ///   within 10 tiles sideways and 6 tiles up or down, it crouches for the last 0.35 s (a
    ///   warning the player can read) and then jumps one arc towards the hero: 59 px high and
    ///   about 59 px long. In the air it only moves sideways until a wall stops it. It lands
    ///   flush on the floor, like the snail. It can be stomped like every Enemy.
    ///   NO JUMP ANIMATION:
    ///   It is drawn with PixelTexture rectangles (squashed while it crouches, stretched in
    ///   the air), so it needs no texture.
    ///   DESIGN PATTERNS APPLIED:
    ///   [TEMPLATE METHOD PATTERN - Override]
    ///   Inherits gravity from GroundEnemy and the Draw contract from Enemy; it provides its
    ///   own Update (the jump rhythm) and Draw (rectangles).
    ///   [OBSERVER PATTERN] Publishes FrogJumped for the sound; it does not know who listens.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only the jump behaviour and look. Gravity is GroundEnemy, the hero's position is
    ///       asked from IWorldQuery.
    ///   [D] Depends on IWorldQuery and IEventBus, so tests use a small level and a fake bus.
    /// </summary>
    public class Frog : GroundEnemy
    {
        public const float JumpInterval = 1.8f;   // seconds between two jumps
        public const float CrouchTime = 0.35f;    // the warning before a jump
        public const float JumpSpeed = 420f;      // upwards, px/s: 59 px high
        public const float AirSpeed = 100f;       // sideways in the air, px/s: about 59 px per jump
        public const float SightX = 160f;         // hero within this many px sideways
        public const float SightY = 96f;          // and within this many px up or down

        private static readonly Color Body = new Color(70, 170, 70);
        private static readonly Color Belly = new Color(170, 225, 120);
        private static readonly Color Legs = new Color(45, 120, 55);
        private static readonly Color Eye = Color.White;
        private static readonly Color Pupil = new Color(20, 20, 20);

        private readonly IEventBus _events;
        private float _timer;
        private float _airVelocityX;
        private bool _facingRight = true;

        public override Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, 16, 14);

        /// <summary>True during the last moments before a jump (drawn squashed).</summary>
        public bool IsCrouching => _timer >= JumpInterval - CrouchTime;

        /// <summary>True while the frog is not standing on a block.</summary>
        public bool IsAirborne { get; private set; }

        public Frog(Vector2 position, IWorldQuery world, IEventBus events = null) : base(null, position, world)
        {
            _events = events;
        }

        public override void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            IsAirborne = !ApplyGravity(dt);

            if (IsAirborne)
            {
                MoveHorizontally(_airVelocityX * dt);
                return;
            }

            _airVelocityX = 0;
            Vector2 toHero = World.HeroCenter - Bounds.Center.ToVector2();
            bool heroNear = System.Math.Abs(toHero.X) <= SightX && System.Math.Abs(toHero.Y) <= SightY;

            // The timer only runs while the hero is near, so a far frog sits still and a
            // near one jumps on a steady rhythm
            if (!heroNear)
            {
                _timer = 0;
                return;
            }

            if (toHero.X != 0) _facingRight = toHero.X > 0;
            _timer += dt;

            if (_timer >= JumpInterval) Jump();
        }

        private void Jump()
        {
            _timer = 0;
            VelocityY = -JumpSpeed;
            _airVelocityX = _facingRight ? AirSpeed : -AirSpeed;
            IsAirborne = true;
            _events?.Publish(new FrogJumped(new Vector2(Bounds.Center.X, Bounds.Bottom)));
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (IsDead) return;

            // The body is 16 wide; its height shows what the frog is doing
            int height = IsAirborne ? 14 : IsCrouching ? 8 : 11;
            int x = Bounds.X;
            int bottom = Bounds.Bottom;
            int top = bottom - height;

            if (IsAirborne)
            {
                // Legs stretched out behind the body
                int back = _facingRight ? x - 2 : x + 14;
                PixelTexture.Fill(spriteBatch, new Rectangle(back, bottom - 4, 4, 4), Legs);
            }
            else
            {
                PixelTexture.Fill(spriteBatch, new Rectangle(x, bottom - 4, 16, 4), Legs);
            }

            PixelTexture.Fill(spriteBatch, new Rectangle(x + 1, top, 14, height - 2), Body);
            PixelTexture.Fill(spriteBatch, new Rectangle(x + 4, bottom - 6, 8, 3), Belly);

            // Two eyes on top, the pupils look at the side the frog faces
            int pupilShift = _facingRight ? 2 : 0;
            foreach (int eyeX in new[] { x + 2, x + 9 })
            {
                PixelTexture.Fill(spriteBatch, new Rectangle(eyeX, top - 2, 5, 4), Eye);
                PixelTexture.Fill(spriteBatch, new Rectangle(eyeX + pupilShift, top - 1, 2, 3), Pupil);
            }
        }
    }
}
