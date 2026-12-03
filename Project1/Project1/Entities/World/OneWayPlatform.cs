using CherryCollector.Core;
using CherryCollector.Levels;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.World
{
    /// <summary>
    ///   OneWayPlatform CLASS - A PLANK THE HERO CAN JUMP UP THROUGH
    ///   PURPOSE:
    ///   A thin platform (map character '-'). The hero rises through it from below,
    ///   lands on top of it, walks through it from the side and drops through it with
    ///   Down. All of that is in PhysicsManager: it treats CollisionType.OneWay as solid
    ///   only for a body that comes down from above. This class only has a hitbox and a look.
    ///   DESIGN PATTERNS APPLIED:
    ///   [FACTORY PATTERN - Product] Created from '-' by LevelObjectFactory (registered in DefaultObjects).
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only describes where the plank is and how it looks.
    ///   [L] Substitutable for any IGameObject; moving platforms use the same CollisionType.
    ///   Snails ignore it: it is not CollisionType.Block, so IWorldQuery does not report it.
    /// </summary>
    public class OneWayPlatform : IGameObject
    {
        /// <summary>The plank is 16 wide and 6 high, at the top of its tile.</summary>
        public const int Thickness = 6;

        private static readonly Color Wood = new Color(150, 100, 55);
        private static readonly Color WoodLight = new Color(200, 150, 90);
        private static readonly Color WoodDark = new Color(95, 60, 35);

        public Rectangle Bounds { get; }
        public CollisionType CollisionType => CollisionType.OneWay;

        public OneWayPlatform(Rectangle bounds)
        {
            Bounds = bounds;
        }

        public OneWayPlatform(Vector2 position) : this(new Rectangle((int)position.X, (int)position.Y, Level.TileSize, Thickness))
        {
        }

        public void Update(GameTime gameTime)
        {
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            DrawPlank(spriteBatch, Bounds, Wood, WoodLight, WoodDark);
        }

        /// <summary>A plank with a light top edge, a dark bottom edge and two nails. Shared with MovingPlatform.</summary>
        public static void DrawPlank(SpriteBatch spriteBatch, Rectangle area, Color body, Color light, Color dark)
        {
            PixelTexture.Fill(spriteBatch, area, body);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X, area.Y, area.Width, 1), light);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X, area.Bottom - 1, area.Width, 1), dark);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 2, area.Y + 2, 1, 1), dark);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.Right - 3, area.Y + 2, 1, 1), dark);
        }

        public void OnCollision(IGameObject other)
        {
        }
    }
}
