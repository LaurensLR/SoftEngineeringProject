using CherryCollector.Core;
using CherryCollector.Systems.Events;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.World
{
    /// <summary>
    ///   GoldenCherry CLASS - AN OPTIONAL SECRET COLLECTIBLE
    ///   PURPOSE:
    ///   A golden cherry (map character '*') hidden somewhere in a level. The door does not need
    ///   it: it is not a Cherry, so LevelManager does not count it in CherryCollected totals or
    ///   AllCherriesCollected. GameStats counts it per level and the win screen shows the total.
    ///   It is drawn with PixelTexture (two gold berries, two stems and a twinkle), bobs like a
    ///   cherry and publishes GoldenCherryCollected.
    ///   DESIGN PATTERNS APPLIED:
    ///   [FACTORY PATTERN - Product] Created from '*' by LevelObjectFactory.
    ///   [OBSERVER PATTERN] Publishes GoldenCherryCollected; GameStats and AudioManager listen.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Collected state and look only.
    ///   [O] ICollectable: LevelManager removes it without a new type check.
    /// </summary>
    public class GoldenCherry : IGameObject, ICollectable
    {
        private const int Size = 16;
        private const int BerryRows = 6;
        private const int BerryColumns = 6;

        private static readonly Color Gold = new Color(255, 205, 40);
        private static readonly Color GoldLight = new Color(255, 245, 170);
        private static readonly Color Stem = new Color(150, 110, 20);

        // The stems run from the top (column 8, row 1) down to the two berries
        private static readonly Point[] StemPixels =
        {
            new Point(8, 1), new Point(8, 2), new Point(7, 3), new Point(7, 4), new Point(6, 5), new Point(5, 6), new Point(4, 7),
            new Point(9, 3), new Point(10, 4), new Point(10, 5), new Point(11, 6), new Point(11, 7), new Point(11, 8),
        };

        private readonly IEventBus _events;
        private float _time;

        public Vector2 Position { get; }
        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, Size, Size);
        public CollisionType CollisionType => CollisionType.Item;
        public bool IsCollected { get; private set; }

        public GoldenCherry(Vector2 position, IEventBus events = null)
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

            int x = (int)Position.X;
            int y = (int)Position.Y + (int)Bobbing.Offset(_time, Position.X);

            foreach (var pixel in StemPixels)
                PixelTexture.Fill(spriteBatch, new Rectangle(x + pixel.X, y + pixel.Y, 1, 1), Stem);

            DrawBerry(spriteBatch, x + 1, y + 8);
            DrawBerry(spriteBatch, x + 9, y + 9);

            // A twinkle that comes and goes
            if ((int)(_time * 4f) % 3 == 0)
            {
                PixelTexture.Fill(spriteBatch, new Rectangle(x + 13, y, 1, 3), GoldLight);
                PixelTexture.Fill(spriteBatch, new Rectangle(x + 12, y + 1, 3, 1), GoldLight);
            }
        }

        // A round berry: a 6x6 block without its four corners, and a bright pixel
        private static void DrawBerry(SpriteBatch spriteBatch, int left, int top)
        {
            for (int row = 0; row < BerryRows; row++)
            {
                bool edge = row == 0 || row == BerryRows - 1;
                int from = edge ? 1 : 0;
                int width = edge ? BerryColumns - 2 : BerryColumns;
                PixelTexture.Fill(spriteBatch, new Rectangle(left + from, top + row, width, 1), Gold);
            }
            PixelTexture.Fill(spriteBatch, new Rectangle(left + 1, top + 1, 2, 2), GoldLight);
        }

        public void OnCollision(IGameObject other)
        {
            if (IsCollected || other.CollisionType != CollisionType.Hero) return;

            IsCollected = true;
            _events?.Publish(new GoldenCherryCollected(Position));
        }
    }
}
