using CherryCollector.Core;
using CherryCollector.Levels;
using CherryCollector.Systems.Events;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.World
{
    /// <summary>
    ///   Checkpoint CLASS - A FLAG THAT MOVES THE RESPAWN POINT
    ///   PURPOSE:
    ///   A flag (map character 'F'). When the hero touches a flag that is not raised, the flag
    ///   goes up and CheckpointReached is published. LevelManager listens, remembers the
    ///   point as RespawnPoint and lowers every other flag, so only the last flag touched is raised.
    ///   The hero respawns there after falling out of the level (see Hero).
    ///   HOW IT LOOKS:
    ///   A pole on the tile, 32 pixels high. A lowered flag is a grey rag at the foot of the
    ///   pole, a raised flag is a green banner at the top. Drawn with PixelTexture.
    ///   DESIGN PATTERNS APPLIED:
    ///   [FACTORY PATTERN - Product] Created from 'F' by LevelObjectFactory.
    ///   [OBSERVER PATTERN] Publishes CheckpointReached; it does not know who listens.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only its own raised state and look. Where the hero respawns is LevelManager's business.
    /// </summary>
    public class Checkpoint : IGameObject
    {
        private static readonly Color Pole = new Color(200, 200, 205);
        private static readonly Color Lowered = new Color(120, 120, 130);
        private static readonly Color Raised = new Color(70, 200, 90);
        private static readonly Color RaisedLight = new Color(150, 240, 150);

        private const int HeroHeight = 28;

        private readonly IEventBus _events;

        public Vector2 Position { get; }

        /// <summary>The hero starts here after a fall: its feet on the bottom of the flag's tile.</summary>
        public Vector2 RespawnPoint => new Vector2(Position.X, Position.Y + Level.TileSize - HeroHeight);

        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y - Level.TileSize, Level.TileSize, 2 * Level.TileSize);
        public CollisionType CollisionType => CollisionType.Item;

        /// <summary>True for the flag the hero touched last. LevelManager lowers the others.</summary>
        public bool IsRaised { get; internal set; }

        public Checkpoint(Vector2 position, IEventBus events = null)
        {
            Position = position;
            _events = events;
        }

        public void Update(GameTime gameTime)
        {
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            var area = Bounds;
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 3, area.Y, 2, area.Height), Pole);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 1, area.Bottom - 2, 6, 2), Pole);

            if (IsRaised)
            {
                PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 5, area.Y + 1, 10, 7), Raised);
                PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 5, area.Y + 1, 10, 2), RaisedLight);
            }
            else
            {
                PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 5, area.Bottom - 8, 6, 4), Lowered);
            }
        }

        public void OnCollision(IGameObject other)
        {
            if (IsRaised || other.CollisionType != CollisionType.Hero) return;

            IsRaised = true;
            _events?.Publish(new CheckpointReached(RespawnPoint));
        }
    }
}
