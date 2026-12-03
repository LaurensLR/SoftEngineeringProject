using CherryCollector.Core;
using CherryCollector.Levels;
using CherryCollector.Systems.Events;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.World
{
    /// <summary>The three phases of a crumbling block.</summary>
    public enum CrumbleState { Solid, Shaking, Gone }

    /// <summary>
    ///   CrumblingBlock CLASS - A BLOCK THAT FALLS AWAY UNDER THE HERO
    ///   PURPOSE:
    ///   A block (map character '%') that behaves like a solid tile until the hero stands on it.
    ///   It then shakes for ShakeSeconds (0.5 s, still solid), falls away and is gone for
    ///   GoneSeconds (3 s), then comes back.
    ///   HOW IT WORKS:
    ///     • State machine Solid -> Shaking -> Gone -> Solid, driven by Update
    ///     • CollisionType is Block while Solid or Shaking and None while Gone, so
    ///       PhysicsManager, snails and IWorldQuery see it appear and disappear without
    ///       any special case
    ///     • Standing on it is reported by Hero through IStandable (an edge contact is no overlap,
    ///       so OnCollision cannot tell)
    ///     • while shaking only the drawing jitters; Bounds never changes
    ///     • it waits to come back while the hero is inside its place, so the hero never gets stuck in it
    ///   DESIGN PATTERNS APPLIED:
    ///   [STATE] A small enum state machine inside the object, because the three phases share
    ///   all data and have no behaviour beyond the timer.
    ///   [FACTORY PATTERN - Product] Created from '%' by LevelObjectFactory.
    ///   [OBSERVER PATTERN] Publishes BlockCrumbled when it falls.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Its own timer and look.
    ///   [O] Hero only knows IStandable.
    /// </summary>
    public class CrumblingBlock : IGameObject, IStandable
    {
        public const float ShakeSeconds = 0.5f;
        public const float GoneSeconds = 3f;
        private const float FallDrawSeconds = 0.35f; // how long the falling piece stays visible

        private static readonly Color Sand = new Color(205, 170, 110);
        private static readonly Color SandLight = new Color(235, 205, 145);
        private static readonly Color Crack = new Color(110, 80, 45);

        private readonly IEventBus _events;
        private float _timer;
        private bool _occupied; // the hero overlapped it since the last Update

        public Vector2 Position { get; }
        public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, Level.TileSize, Level.TileSize);
        public CrumbleState State { get; private set; } = CrumbleState.Solid;
        public CollisionType CollisionType => State == CrumbleState.Gone ? CollisionType.None : CollisionType.Block;

        public CrumblingBlock(Vector2 position, IEventBus events = null)
        {
            Position = position;
            _events = events;
        }

        public void OnStoodOn()
        {
            if (State != CrumbleState.Solid) return;

            State = CrumbleState.Shaking;
            _timer = 0;
        }

        public void Update(GameTime gameTime)
        {
            bool occupied = _occupied;
            _occupied = false;
            if (State == CrumbleState.Solid) return;

            _timer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (State == CrumbleState.Shaking && _timer >= ShakeSeconds)
            {
                State = CrumbleState.Gone;
                _timer = 0;
                _events?.Publish(new BlockCrumbled(Position));
            }
            else if (State == CrumbleState.Gone && _timer >= GoneSeconds && !occupied)
            {
                State = CrumbleState.Solid;
                _timer = 0;
            }
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            var area = Bounds;

            if (State == CrumbleState.Shaking)
            {
                area.X += (int)(_timer * 40f) % 2 == 0 ? -1 : 1; // jitters, 20 times a second
            }
            else if (State == CrumbleState.Gone)
            {
                if (_timer >= FallDrawSeconds) return;

                // The block drops with gravity and fades out
                area.Y += (int)(900f * _timer * _timer);
                DrawBlock(spriteBatch, area, 1f - _timer / FallDrawSeconds);
                return;
            }

            DrawBlock(spriteBatch, area, 1f);
        }

        private static void DrawBlock(SpriteBatch spriteBatch, Rectangle area, float opacity)
        {
            PixelTexture.Fill(spriteBatch, area, Sand * opacity);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X, area.Y, area.Width, 2), SandLight * opacity);

            // Cracks
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 4, area.Y + 4, 1, 5), Crack * opacity);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 5, area.Y + 8, 3, 1), Crack * opacity);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 10, area.Y + 6, 1, 6), Crack * opacity);
            PixelTexture.Fill(spriteBatch, new Rectangle(area.X + 8, area.Y + 11, 2, 1), Crack * opacity);
        }

        public void OnCollision(IGameObject other)
        {
            _occupied = true;
        }
    }
}
