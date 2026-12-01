using CherryCollector.Core;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using CherryCollector.Systems;
using CherryCollector.Systems.Input;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    /// <summary>
    /// Test double for IInputReader (Strategy pattern): the test sets the input directly.
    /// X = move (-1/0/1), Y greater than 0 = jump held.
    /// </summary>
    public class FakeInput : IInputReader
    {
        public Vector2 Value { get; set; }

        public Vector2 ReadInput() => Value;

        public void Set(float x, bool jump) => Value = new Vector2(x, jump ? 1 : 0);
    }

    /// <summary>Plain IMovable so PhysicsManager can be tested without a Hero.</summary>
    public class TestBody : IMovable
    {
        public Vector2 Position { get; set; }
        public Vector2 Speed { get; set; } = new Vector2(150f, 0);
        public IInputReader InputReader { get; set; }
        public int Width => 26;
        public int Height => 28;
    }

    /// <summary>Minimal IGameObject that looks like the hero to cherries and doors.</summary>
    public class StubHero : IGameObject
    {
        public Rectangle Bounds => new Rectangle(0, 0, 26, 28);
        public CollisionType CollisionType => CollisionType.Hero;
        public void OnCollision(IGameObject other) { }
        public void Update(GameTime gameTime) { }
        public void Draw(Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch) { }
    }

    public static class TestWorld
    {
        public const float Dt = 1f / 60f;

        // A floor top at y = 200 puts a 28 px high body at Position.Y = 172
        public const int FloorY = 200;
        public const float StandingY = FloorY - 28;

        public static GameTime Frame() => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(Dt));

        /// <summary>A row of 16x16 tiles covering [fromX, toX) with its top at y.</summary>
        public static List<IGameObject> Floor(int fromX, int toX, int y = FloorY)
        {
            var list = new List<IGameObject>();
            for (int x = fromX; x < toX; x += 16)
                list.Add(new Tile(null, new Rectangle(x, y, 16, 16)));
            return list;
        }

        /// <summary>A real LevelManager (null textures) whose level is replaced by the given objects.</summary>
        public static LevelManager EmptyLevel(params IGameObject[] objects)
        {
            var factory = new LevelObjectFactory(null, null, null, null, null, null);
            var level = new LevelManager(factory);
            level.CurrentLevelObjects.Clear();
            level.CurrentLevelObjects.AddRange(objects);
            return level;
        }

        public static Hero CreateHero(FakeInput input, LevelManager level, Vector2 position, GameSettings settings = null)
        {
            var hero = new Hero(null, null, null, null, input, level, new CollisionManager(), new PhysicsManager(),
                settings ?? new GameSettings());
            hero.Reset(position);
            return hero;
        }
    }
}
