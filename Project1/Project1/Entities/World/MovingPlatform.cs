using System;
using CherryCollector.Core;
using CherryCollector.Levels;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.Entities.World
{
    /// <summary>
    ///   MovingPlatform CLASS - A ONE-WAY PLATFORM THAT TRAVELS BACK AND FORTH
    ///   PURPOSE:
    ///   One 16 pixel piece of a moving platform (map characters '=' and '|'). It behaves like a
    ///   OneWayPlatform (the hero lands on top, rises through it from below) and the hero is
    ///   carried along while standing on it.
    ///   HOW IT WORKS:
    ///     • '=' moves right from where it is drawn in the map and back: horizontal. '|' moves
    ///       up from there and back down: vertical. The map position is the start (the left
    ///       or the lowest point); the path is TravelTiles tiles long and must be free of blocks
    ///     • consecutive '=' (or '|') characters are separate pieces that all start together and
    ///       move with the same speed, so side by side they are one wide platform
    ///     • the position is a function of the time since the level started, so pieces never drift apart
    ///     • Bounds is rounded to whole pixels. Delta is how many pixels Bounds moved in the last
    ///       Update (ICarrier); Hero moves by it, so it keeps the exact height above the plank (a wall stops the hero)
    ///     • the platform does not push the hero: it is one-way, so a body beside or below it is never in the way
    ///   DESIGN PATTERNS APPLIED:
    ///   [FACTORY PATTERN - Product] Created from '=' and '|' by LevelObjectFactory.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Moves itself and draws itself; the hero decides whether it is carried.
    ///   [D] Hero depends on ICarrier, not on this class.
    /// </summary>
    public class MovingPlatform : IGameObject, ICarrier
    {
        /// <summary>How far the platform travels from its start, in tiles.</summary>
        public const int TravelTiles = 6;

        private const float Speed = 40f; // pixels per second

        private static readonly Color Steel = new Color(110, 125, 150);
        private static readonly Color SteelLight = new Color(170, 185, 210);
        private static readonly Color SteelDark = new Color(60, 70, 90);

        private readonly Vector2 _start;
        private readonly Vector2 _direction;
        private float _time;
        private Rectangle _bounds;

        public Rectangle Bounds => _bounds;
        public CollisionType CollisionType => CollisionType.OneWay;
        public Point Delta { get; private set; }

        /// <summary>The platform as it stands at the far end of its path (used by the level checker).</summary>
        public Rectangle FarBounds => BoundsAt(TravelTiles * Level.TileSize);

        /// <param name="position">The map tile: the start of the path.</param>
        /// <param name="vertical">False: travels to the right. True: travels up.</param>
        public MovingPlatform(Vector2 position, bool vertical)
        {
            _start = position;
            _direction = vertical ? new Vector2(0, -1) : new Vector2(1, 0);
            _bounds = BoundsAt(0);
        }

        public void Update(GameTime gameTime)
        {
            _time += (float)gameTime.ElapsedGameTime.TotalSeconds;

            var before = _bounds;
            _bounds = BoundsAt(PingPong(_time * Speed, TravelTiles * Level.TileSize));
            Delta = new Point(_bounds.X - before.X, _bounds.Y - before.Y);
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            OneWayPlatform.DrawPlank(spriteBatch, _bounds, Steel, SteelLight, SteelDark);
        }

        public void OnCollision(IGameObject other)
        {
        }

        // 0 .. length .. 0 .. length ...
        private static float PingPong(float distance, float length)
        {
            float d = distance % (2 * length);
            return d <= length ? d : 2 * length - d;
        }

        private Rectangle BoundsAt(float travelled)
        {
            var at = _start + _direction * travelled;
            return new Rectangle((int)Math.Round(at.X), (int)Math.Round(at.Y), Level.TileSize, OneWayPlatform.Thickness);
        }
    }
}
