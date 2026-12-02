using CherryCollector.Core;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using CherryCollector.States.GameStates;
using CherryCollector.Systems;
using CherryCollector.Systems.Events;
using CherryCollector.Systems.Input;
using CherryCollector.Systems.Save;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CherryCollector.Tests
{
    /// <summary>
    /// IGameContext without a GraphicsDevice: real hero, level manager and HUD (all with null
    /// textures), a settable input and a recorded state change. Lets a state run in a test.
    /// </summary>
    public class FakeGameContext : IGameContext
    {
        private readonly FakeInput _input = new FakeInput();

        public FakeGameContext(params IGameObject[] levelObjects)
        {
            Events = new GameEvents();
            Stats = new GameStats(Events);
            Levels = TestWorld.EmptyLevel(levelObjects);
            Hero = TestWorld.CreateHero(_input, Levels, new Vector2(100, 100), events: Events);
            UI = new UIManager(null, Hero, Levels, Settings, Stats);
            SaveStore = new InMemorySaveStore();
            Progress = new ProgressTracker(Events, SaveStore, Settings, Stats, Bindings);
            Particles = new ParticleSystem(Events);
        }

        public IGameState ChangedTo { get; private set; }
        public bool ExitCalled { get; private set; }

        /// <summary>The level number of the last StartGameAt call (0 = never called).</summary>
        public int StartedAtLevel { get; private set; }

        /// <summary>The in-memory save behind Progress.</summary>
        public InMemorySaveStore SaveStore { get; }
        public ProgressTracker Progress { get; }

        public Hero Hero { get; }
        public LevelManager Levels { get; }
        public UIManager UI { get; }
        public ParticleSystem Particles { get; }
        public SpriteFont Font => null;
        public Matrix ScaleMatrix => Matrix.Identity;
        public Matrix ViewTransform => Matrix.Identity;
        public Camera2D Camera { get; } = new Camera2D(800, 480);
        public GameSettings Settings { get; } = new GameSettings();
        public IEventBus Events { get; }
        public GameStats Stats { get; }
        public InputState Input { get; set; }
        public InputBindings Bindings { get; } = InputBindings.Default;

        /// <summary>The key that "went down" this frame (the CONTROLS screen reads it); null = none.</summary>
        public Keys? PressedKey { get; set; }

        /// <summary>0 (the default) = no fades, the next level starts at once.</summary>
        public float FadeSeconds { get; set; }

        public void ChangeState(IGameState newState) => ChangedTo = newState;
        public void ResetGame() { }
        public void StartGameAt(int levelNumber) => StartedAtLevel = levelNumber;
        public void RestartLevel() { }
        public void FocusCameraOnHero() { }
        public void Exit() => ExitCalled = true;
    }

    public class PlayingStateTests
    {
        [Fact]
        public void Update_RunsTheHeroAndTheCamera_WithoutChangingState()
        {
            var context = new FakeGameContext();
            context.Levels.CurrentLevelObjects.AddRange(TestWorld.Floor(0, 800));
            var state = new PlayingState();
            float startY = context.Hero.Position.Y;

            for (int i = 0; i < 5; i++) state.Update(context, TestWorld.Frame());

            Assert.True(context.Hero.Position.Y > startY, "hero should fall: PlayingState updates the hero");
            Assert.Null(context.ChangedTo);
        }

        [Fact]
        public void Update_CountsPlayTimeInTheStats()
        {
            var context = new FakeGameContext();
            context.Events.Publish(new LevelStarted(1));
            var state = new PlayingState();

            for (int i = 0; i < 60; i++) state.Update(context, TestWorld.Frame());

            Assert.InRange(context.Stats.TotalSeconds, 0.99f, 1.01f);
        }

        [Fact]
        public void Update_PausePressed_ChangesToPauseState()
        {
            var context = new FakeGameContext();
            context.Input = new InputState(PausePressed: true);

            new PlayingState().Update(context, TestWorld.Frame());

            Assert.IsType<PauseState>(context.ChangedTo);
        }

        [Fact]
        public void Update_HeroInOpenDoor_StartsTheNextLevel_AndPublishesLevelCompleted()
        {
            var door = new Door(null, new Vector2(100, 200)); // bounds 100,176 32x48
            var context = new FakeGameContext(door);
            context.Hero.Respawn(new Vector2(100, 180));
            var completed = new List<LevelCompleted>();
            context.Events.Subscribe<LevelCompleted>(completed.Add);

            new PlayingState().Update(context, TestWorld.Frame());

            Assert.Equal(2, context.Levels.CurrentLevelNumber);
            Assert.Equal(1, Assert.Single(completed).LevelNumber);
            Assert.Equal(context.Levels.SpawnPoint, context.Hero.Position);
            Assert.Null(context.ChangedTo);
        }

        [Fact]
        public void Update_HeroInOpenDoorWithFades_FreezesTheLevelWhileItGoesDark_ThenStartsTheNextLevelAtBlack()
        {
            var door = new Door(null, new Vector2(100, 200));
            var context = new FakeGameContext(door) { FadeSeconds = 0.3f };
            context.Hero.Respawn(new Vector2(100, 180));
            var completed = new List<LevelCompleted>();
            context.Events.Subscribe<LevelCompleted>(completed.Add);
            var state = new PlayingState();

            state.Update(context, TestWorld.Frame()); // enters the door: the fade starts
            Vector2 heroInDoor = context.Hero.Position;
            for (int i = 0; i < 5; i++) state.Update(context, TestWorld.Frame()); // 0.08 s more: still going dark

            Assert.Equal(1, context.Levels.CurrentLevelNumber);
            Assert.Equal(heroInDoor, context.Hero.Position); // frozen, so the hero cannot leave the door twice

            for (int i = 0; i < 20; i++) state.Update(context, TestWorld.Frame()); // past the black middle and the fade in

            Assert.Equal(2, context.Levels.CurrentLevelNumber);
            Assert.Equal(1, Assert.Single(completed).LevelNumber);
            Assert.Null(context.ChangedTo);
        }

        [Fact]
        public void Update_HeroInOpenDoorOfTheLastLevel_ChangesToWinState()
        {
            var door = new Door(null, new Vector2(100, 200));
            var context = new FakeGameContext(door);
            context.Levels.NextLevel();
            context.Levels.NextLevel();
            context.Levels.CurrentLevelObjects.Clear();
            context.Levels.CurrentLevelObjects.Add(door);
            context.Hero.Respawn(new Vector2(100, 180));

            new PlayingState().Update(context, TestWorld.Frame());

            Assert.IsType<WinState>(context.ChangedTo);
        }

        [Fact]
        public void Update_HeroAtLockedDoor_StaysOnTheLevel()
        {
            var door = new Door(null, new Vector2(100, 200));
            var context = new FakeGameContext(door, new Cherry(null, new Vector2(300, 100)));
            context.Hero.Respawn(new Vector2(100, 180));

            new PlayingState().Update(context, TestWorld.Frame());

            Assert.Equal(1, context.Levels.CurrentLevelNumber);
            Assert.Null(context.ChangedTo);
        }
    }
}
