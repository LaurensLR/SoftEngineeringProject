using CherryCollector.Core;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using CherryCollector.Systems;
using CherryCollector.Systems.Events;
using CherryCollector.Systems.Input;
using Microsoft.Xna.Framework;

namespace CherryCollector.Tests
{
    /// <summary>
    /// Test double for IInputReader (Strategy pattern): the test sets the input directly.
    /// The test sets move (-1/0/1) and jump held; like a real reader it reports JumpPressed
    /// only on the first read after the jump went down, so read it once per frame.
    /// </summary>
    public class FakeInput : IInputReader
    {
        private float _move;
        private bool _jump;
        private bool _wasJump;
        private bool _down;
        private bool _wasDown;

        public void Set(float x, bool jump, bool down = false)
        {
            _move = x;
            _jump = jump;
            _down = down;
        }

        public InputState ReadInput()
        {
            bool pressed = _jump && !_wasJump;
            _wasJump = _jump;
            bool dropPressed = _down && !_wasDown;
            _wasDown = _down;
            return new InputState(_move, _jump, pressed, DownHeld: _down, DropPressed: dropPressed);
        }
    }

    /// <summary>Plain IMovable so PhysicsManager can be tested without a Hero.</summary>
    public class TestBody : IMovable
    {
        public Vector2 Position { get; set; }
        public Vector2 Speed { get; set; } = new Vector2(150f, 0);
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

        /// <summary>The factory of the game with null textures (objects are never drawn in tests).</summary>
        public static LevelObjectFactory Factory(IEventBus events = null) =>
            DefaultObjects.CreateFactory(new LevelTextures(null, null, null, null, null, null), events);

        /// <summary>A real LevelManager over the three small test maps (see TestLevels).</summary>
        public static LevelManager CreateLevelManager() => new LevelManager(Factory(), TestLevels.Repository());

        /// <summary>A level manager on the given maps whose factory and manager share one event bus (checkpoints need it).</summary>
        public static LevelManager CreateLevelManager(IEventBus events, params string[][] maps) =>
            new LevelManager(Factory(events), new InMemoryLevelRepository(maps), events);

        /// <summary>A real LevelManager (null textures) whose level is replaced by the given objects.</summary>
        public static LevelManager EmptyLevel(params IGameObject[] objects)
        {
            var level = CreateLevelManager();
            level.CurrentLevelObjects.Clear();
            level.CurrentLevelObjects.AddRange(objects);
            return level;
        }

        public static Hero CreateHero(FakeInput input, LevelManager level, Vector2 position, GameSettings settings = null, IEventBus events = null)
        {
            var hero = new Hero(null, null, null, null, input, level, new CollisionManager(), new PhysicsManager(),
                settings ?? new GameSettings(), events ?? new GameEvents());
            hero.Reset(position);
            return hero;
        }
    }
}

namespace CherryCollector.Tests
{
    /// <summary>Three small maps for the tests, so they do not depend on the real level files.</summary>
    public static class TestLevels
    {
        // One screen wide (50 columns), like the real levels, so hero tests have room to walk
        public static readonly string[] One =
        {
            "......D" + new string('.', 43),
            "..C" + new string('.', 47),
            "P..#..^" + new string('.', 43),
            new string('#', 50),
        };

        public static readonly string[] Two =
        {
            "..........D",
            "...C.....C.",
            "P.....S....",
            "###########",
        };

        // Rows of different length: the longest (12 columns) decides the width
        public static readonly string[] Three =
        {
            "...........D",
            "C.B",
            "P..#",
            "############",
        };

        public static InMemoryLevelRepository Repository() => new InMemoryLevelRepository(One, Two, Three);
    }
}
