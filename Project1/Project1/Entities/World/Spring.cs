using CherryCollector.Core;
using CherryCollector.Levels;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.World
{
    /// <summary>
    ///   Spring CLASS - A PAD THAT THROWS THE HERO UP
    ///   PURPOSE:
    ///   A spring pad (map character 'J') on the floor of its tile. It is not solid: when the hero
    ///   touches it and is not rising, Hero asks PhysicsManager for a spring bounce (about 140 px
    ///   high, two jumps) and publishes SpringBounced. The pad itself only squashes for a moment.
    ///   DESIGN PATTERNS APPLIED:
    ///   [FACTORY PATTERN - Product] Created from 'J' by LevelObjectFactory.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Hitbox and look. What a bounce does is Hero and PhysicsManager.
    ///   [O] A new bounce strength or a new pad type does not touch the hero's other code.
    /// </summary>
    public class Spring : IGameObject
    {
        public const int Height = 10;

        private const float PressSeconds = 0.18f;

        private static readonly Color Plate = new Color(220, 60, 60);
        private static readonly Color PlateLight = new Color(255, 140, 120);
        private static readonly Color Coil = new Color(200, 200, 210);
        private static readonly Color Base = new Color(90, 90, 105);

        private float _pressTimer;

        public Vector2 Position { get; }

        /// <summary>The pad is 16 wide and 10 high, on the bottom of its tile.</summary>
        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y + Level.TileSize - Height, Level.TileSize, Height);
        public CollisionType CollisionType => CollisionType.Spring;

        /// <summary>True for a moment after the hero touched the pad (drawn squashed).</summary>
        public bool IsPressed => _pressTimer > 0;

        public Spring(Vector2 position)
        {
            Position = position;
        }

        public void Update(GameTime gameTime)
        {
            if (_pressTimer > 0) _pressTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            int x = (int)Position.X;
            int bottom = (int)Position.Y + Level.TileSize;
            int coilHeight = IsPressed ? 2 : 5;

            PixelTexture.Fill(spriteBatch, new Rectangle(x + 1, bottom - 3, 14, 3), Base);

            // Two zigzag bars of the coil
            int coilTop = bottom - 3 - coilHeight;
            PixelTexture.Fill(spriteBatch, new Rectangle(x + 3, coilTop, 2, coilHeight), Coil);
            PixelTexture.Fill(spriteBatch, new Rectangle(x + 11, coilTop, 2, coilHeight), Coil);
            if (!IsPressed) PixelTexture.Fill(spriteBatch, new Rectangle(x + 7, coilTop, 2, coilHeight), Coil);

            PixelTexture.Fill(spriteBatch, new Rectangle(x, coilTop - 3, 16, 3), Plate);
            PixelTexture.Fill(spriteBatch, new Rectangle(x + 1, coilTop - 3, 14, 1), PlateLight);
        }

        public void OnCollision(IGameObject other)
        {
            if (other.CollisionType == CollisionType.Hero) _pressTimer = PressSeconds;
        }
    }
}
