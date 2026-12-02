using CherryCollector.Core;
using CherryCollector.Systems.Events;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.World
{
    /// <summary>
    ///   ExtraLife CLASS - A HEART THAT GIVES BACK A LIFE
    ///   PURPOSE:
    ///   A floating heart (map character 'H'). Touching it gives the hero one life, up to the
    ///   maximum of the game mode (3 normal, 1 hardcore). Lives carry over between levels (backlog
    ///   decision F9), so a heart matters. A hero with full lives does not take it: the heart waits.
    ///   It is drawn with HeartIcon, the same pixel heart as the HUD, and bobs like a cherry.
    ///   DESIGN PATTERNS APPLIED:
    ///   [FACTORY PATTERN - Product] Created from 'H' by LevelObjectFactory.
    ///   [OBSERVER PATTERN] Publishes ExtraLifeCollected for sound and particles.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Collected state and look; the life rules (the cap) are Hero.TryGainLife.
    ///   [O] ICollectable: LevelManager removes it without knowing the type.
    /// </summary>
    public class ExtraLife : IGameObject, ICollectable
    {
        private const int Size = 16;
        private const int HeartPixel = 2;

        private readonly IEventBus _events;
        private float _time;

        public Vector2 Position { get; }
        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, Size, Size);
        public CollisionType CollisionType => CollisionType.Item;
        public bool IsCollected { get; private set; }

        public ExtraLife(Vector2 position, IEventBus events = null)
        {
            Position = position;
            _events = events;
        }

        public void Update(GameTime gameTime)
        {
            _time += (float)gameTime.ElapsedGameTime.TotalSeconds;
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            if (IsCollected) return;

            int width = HeartIcon.Pattern[0].Length * HeartPixel;
            int height = HeartIcon.Pattern.Length * HeartPixel;
            var topLeft = new Point(
                (int)Position.X + (Size - width) / 2,
                (int)Position.Y + (Size - height) / 2 + (int)Bobbing.Offset(_time, Position.X));
            HeartIcon.Draw(spriteBatch, topLeft, full: true, pixelSize: HeartPixel);
        }

        public void OnCollision(IGameObject other)
        {
            if (IsCollected || other is not Hero hero) return;

            if (hero.TryGainLife())
            {
                IsCollected = true;
                _events?.Publish(new ExtraLifeCollected(Position));
            }
        }
    }
}
