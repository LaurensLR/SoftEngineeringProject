using System;
using CherryCollector.Core;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using CherryCollector.States.GameStates;
using CherryCollector.Systems;
using CherryCollector.Systems.Audio;
using CherryCollector.Systems.Capture;
using CherryCollector.Systems.Events;
using CherryCollector.Systems.Input;
using CherryCollector.Systems.Save;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CherryCollector
{
    /// <summary>
    ///      Game1 CLASS - MAIN GAME ENGINE     
    ///   PURPOSE:      
    ///   The central hub of the game. Inherits from MonoGame's Game class and       
    ///   orchestrates the entire game lifecycle: initialization, content loading,   
    ///   the game loop (update + draw), and cleanup.    
    ///   KEY RESPONSIBILITIES:      
    ///     1. Creates and manages all core systems (Physics, Collision, UI, Level)  
    ///     2. Delegates update/draw to the current IGameState  
    ///  3. Handles screen scaling for resolution independence
    ///   4. Provides state transition methods (ChangeState, ResetGame, etc.)   
    ///   5. Implements IGameContext, the narrow view of the game that states use
    ///   DESIGN PATTERNS APPLIED:     
    ///   [STATE PATTERN] 
    ///   The game uses IGameState to manage different screens:     
    ///   - StartState    → Main menu        
    ///     - PlayingState  → Active gameplay
    ///     - PauseState    → Pause menu over the frozen game
    ///     - GameOverState → Death screen           
    ///    - WinState    → Victory screen 
    ///   The current state is stored in _currentState, and Update()/Draw() simply   
    ///   delegate to it. This eliminates massive if-else chains like:    
    ///     BAD:  if (isPlaying) {...} else if (isMenu) {...} else if...     
    ///     GOOD: _currentState.Update(this, gameTime);           
    ///   [DEPENDENCY INJECTION]
    ///   Game1 creates all dependencies and "injects" them into objects:  
    ///     - Hero receives: InputReader, LevelManager, CollisionManager, Physics   
    ///     - States receive: an IGameContext (Game1 behind an interface), never Game1 itself
    ///     - Hero, cherries and LevelManager receive the event bus (OBSERVER: they publish,
    ///       GameStats, ParticleSystem and AudioManager listen, and the camera shakes on hits)
    ///   This makes testing easier and reduces coupling.          
    ///   [STRATEGY PATTERN]        
    ///   ResetGame() vs RestartLevel() - two different reset strategies:    
    ///     - ResetGame(): Full reset to level 0 (from menu or after winning), lives refilled    
    ///     - RestartLevel(): Keep current level, reset hero and refill lives (retry after game over)
    ///   Moving on to the next level keeps the lives (see PlayingState).   
    ///   [DECORATOR] ChangeState() wraps the old and the new state in a TransitionState, which
    ///   fades the screen out and in (about 0.3 s). PlayingState fades between levels with the
    ///   same FadeSeconds. Capture mode skips both fades.
    ///   [OBSERVER] ProgressTracker listens for completed levels and saves the progress.
    ///   [OBSERVER] The sound (AudioManager, not in capture mode) and the particles listen to
    ///   the event bus; M toggles GameSettings.Muted here, in the one place every state shares.
    ///   SOLID PRINCIPLES APPLIED:       
    ///   [O] Open/Closed Principle (OCP):       
    ///       Game1 is OPEN for extension (add new states) but CLOSED for  
    ///       modification. Adding a PauseState doesn't require changing Update().  
    ///   [D] Dependency Inversion Principle (DIP):        
    ///       Game1 depends on abstractions (IGameState, IInputReader) not  
    ///       concrete implementations. The input is a PolledInput around a CompositeInputReader
    ///       (keyboard + gamepad), read once per frame; capture mode swaps in the script.   
    ///   [S] Single Responsibility Principle (SRP):   
    ///     Game1 orchestrates, but delegates actual work to specialized classes: 
    ///       - Physics → PhysicsManager   
    ///       - Collisions → CollisionManager           
    ///       - UI → UIManager   
    ///       - Levels → LevelManager 
    ///   SCREEN SCALING SYSTEM:
    ///   F11 or Alt+Enter toggles windowed (1280x720) and fullscreen; the matrix is rebuilt then.
    ///   The game is designed for 800x480 (VirtualWidth x VirtualHeight).     
    ///   ScaleMatrix transforms this to any screen resolution while maintaining     
    ///   aspect ratio and centering the view. All game logic uses virtual coords.  
    ///   CAMERA:
    ///   Levels can be wider or higher than the virtual screen. Camera2D scrolls the level
    ///   (PlayingState draws it with Camera matrix * ViewTransform); the HUD and menus are
    ///   drawn with ViewTransform only, so they stay fixed on screen.
    /// </summary>
    public class Game1 : Game, IGameContext
    {
        // MONOGAME CORE OBJECTS
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;

        // GAME OBJECTS - exposed to the states through IGameContext (DI pattern)
        public Hero Hero { get; private set; }
        public LevelManager Levels { get; private set; }
        public UIManager UI { get; private set; }
        public SpriteFont Font { get; private set; }
        public GameSettings Settings { get; } = new GameSettings(); // options: hardcore, volumes, mute, fullscreen, reduce motion, show timer

        /// <summary>OBSERVER: everything that happens in the game is published here.</summary>
        public IEventBus Events { get; } = new GameEvents();

        /// <summary>Counts deaths, cherries and time per level by listening to Events.</summary>
        public GameStats Stats { get; }

        /// <summary>
        /// Loads and saves progress (unlocked levels, best times, settings) by listening to Events.
        /// Capture mode uses an in-memory save, so a screenshot run never touches the real file.
        /// </summary>
        public ProgressTracker Progress { get; }

        /// <summary>Sparkles, puffs and dust, spawned by listening to Events (pooled, nothing allocated per frame).</summary>
        public ParticleSystem Particles { get; }

        // Sound effects and music; null in capture mode (no sound, nothing to wait for)
        private AudioManager _audio;

        /// <summary>The input of this frame; the real reader is read once per Update.</summary>
        public InputState Input => _input.Current;
        private PolledInput _input;

        /// <summary>The keys of the keyboard reader. The save file fills them in; the CONTROLS screen changes them.</summary>
        public InputBindings Bindings { get; } = InputBindings.Default;

        /// <summary>Any key that went down this frame, for binding a key on the CONTROLS screen.</summary>
        public Keys? PressedKey { get; private set; }
        private readonly KeyCapture _keyCapture = new KeyCapture();

        // STATE PATTERN - Current game state (menu, playing, gameover, win)
        private IGameState _currentState;

        // SCREEN SCALING - Resolution independence
        public Matrix ScaleMatrix { get; private set; }

        /// <summary>Transform of the frame being drawn (screen scale, or identity in capture mode). Fixed UI uses it as is.</summary>
        public Matrix ViewTransform { get; private set; } = Matrix.Identity;

        /// <summary>Scrolls the level to follow the hero (virtual screen sized view).</summary>
        public Camera2D Camera { get; }
        private const int VirtualWidth = 800;
        private const int VirtualHeight = 480;
        private const int WindowedWidth = 1280;
        private const int WindowedHeight = 720;
        private bool _fullscreenKeyWasDown; // edge detection for F11 / Alt+Enter

        /// <summary>Total seconds of the fade between two states or levels; 0 = switch at once (capture mode).</summary>
        public float FadeSeconds { get; } = DefaultFadeSeconds;
        private const float DefaultFadeSeconds = 0.3f;

        // CAPTURE MODE - null in a normal run; the game itself never checks what it does
        private readonly CaptureDirector _capture;

        /// <summary>
        /// Constructor: Configures graphics settings before the game starts.
        /// </summary>
        public Game1() : this(null)
        {
        }

        /// <param name="capture">
        /// Capture mode settings (--capture on the command line), or null for a normal game.
        /// Capture mode runs windowed at 800x480 with a fixed 60 fps step and scripted input.
        /// </param>
        public Game1(CaptureOptions capture)
        {
            _capture = capture != null ? new CaptureDirector(capture) : null;
            Stats = new GameStats(Events);
            Progress = new ProgressTracker(Events, _capture?.SaveStore ?? new FileSaveStore(), Settings, Stats, Bindings);
            Particles = new ParticleSystem(Events);
            Camera = new Camera2D(VirtualWidth, VirtualHeight, Settings);

            // Screen shake: big when the hero is hurt or dies, small when it stomps an enemy
            Events.Subscribe<HeroHurt>(_ => Camera.Shake(Camera2D.BigShake));
            Events.Subscribe<HeroDied>(_ => Camera.Shake(Camera2D.BigShake));
            Events.Subscribe<EnemyStomped>(_ => Camera.Shake(Camera2D.SmallShake));

            // After a fall the hero is far away: the camera jumps to the checkpoint instead of flying there
            Events.Subscribe<HeroRespawned>(_ => Camera.Snap(Hero.Bounds.Center.ToVector2()));

            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            Window.Title = "Cherry dungeons";

            if (capture != null)
            {
                FadeSeconds = 0f; // screenshots are taken a few frames after a switch: no fade in the way
                IsMouseVisible = false;
                IsFixedTimeStep = true;
                TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);
                _graphics.PreferredBackBufferWidth = VirtualWidth;
                _graphics.PreferredBackBufferHeight = VirtualHeight;
                _graphics.IsFullScreen = false;
                _graphics.ApplyChanges();
                return;
            }

            IsMouseVisible = true;
            _graphics.HardwareModeSwitch = false;
            SetFullscreen(Settings.Fullscreen);
        }

        /// <summary>
        /// Initialize: Called after constructor. Sets up the scaling matrix
        /// for resolution-independent rendering.
        /// </summary>
        protected override void Initialize()
        {
            UpdateScaleMatrix();

            base.Initialize();
        }

        /// <summary>Fits the virtual 800x480 screen into the current back buffer (scale + letterboxing).</summary>
        private void UpdateScaleMatrix()
        {
            ScaleMatrix = ScreenScale.CreateMatrix(
                GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height, VirtualWidth, VirtualHeight);
        }

        /// <summary>Switches between fullscreen (desktop size) and a 1280x720 window.</summary>
        private void SetFullscreen(bool fullscreen)
        {
            if (fullscreen)
            {
                var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
                _graphics.PreferredBackBufferWidth = mode.Width;
                _graphics.PreferredBackBufferHeight = mode.Height;
            }
            else
            {
                _graphics.PreferredBackBufferWidth = WindowedWidth;
                _graphics.PreferredBackBufferHeight = WindowedHeight;
            }

            _graphics.IsFullScreen = fullscreen;
            _graphics.ApplyChanges();
        }

        // F11 or Alt+Enter, on key press only (holding the key doesn't flicker between modes)
        private bool IsFullscreenTogglePressed()
        {
            var keys = Keyboard.GetState();
            bool alt = keys.IsKeyDown(Keys.LeftAlt) || keys.IsKeyDown(Keys.RightAlt);
            bool down = keys.IsKeyDown(Keys.F11) || (alt && keys.IsKeyDown(Keys.Enter));

            bool pressed = down && !_fullscreenKeyWasDown;
            _fullscreenKeyWasDown = down;
            return pressed;
        }

        /// <summary>
        /// LoadContent: Loads all game assets and creates game objects.
        /// This is where DEPENDENCY INJECTION happens - objects receive their dependencies.
        /// </summary>
        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);

            // Load all textures from Content pipeline
            var walk = Content.Load<Texture2D>("walk");
            var idle = Content.Load<Texture2D>("idle");
            var hurt = Content.Load<Texture2D>("hurt");
            var death = Content.Load<Texture2D>("death");
            var spike = Content.Load<Texture2D>("spike");
            var cherry = Content.Load<Texture2D>("cherry");
            var door = Content.Load<Texture2D>("door");
            var tile = Content.Load<Texture2D>("tile");
            var snail = Content.Load<Texture2D>("snail");
            var bat = Content.Load<Texture2D>("bat");
            Font = Content.Load<SpriteFont>("font");

            // Create factory and managers (FACTORY PATTERN for level objects)
            var factory = DefaultObjects.CreateFactory(new LevelTextures(tile, spike, cherry, door, snail, bat), Events);
            Levels = new LevelManager(factory, new FileLevelRepository(), Events);
            var collisionManager = new CollisionManager();
            var physicsManager = new PhysicsManager();

            // Create input strategy (STRATEGY + COMPOSITE: keyboard and gamepad together, or the script in capture mode)
            IInputReader reader = _capture != null
                ? _capture.Input
                : new CompositeInputReader(new KeyBoardReader(Bindings), new GamePadReader());
            _input = new PolledInput(reader);

            // Create hero with all dependencies injected
            Hero = new Hero(walk, idle, hurt, death, _input, Levels, collisionManager, physicsManager, Settings, Events);
            UI = new UIManager(Font, Hero, Levels, Settings, Stats);

            // Sound (OBSERVER): listens to the event bus; not in capture mode
            if (_capture == null) _audio = new AudioManager(Events, Settings);
            FocusCameraOnHero();

            // STATE PATTERN: Start with menu screen
            ChangeState(new StartState(Font));
        }

        /// <summary>UnloadContent: stops the music and frees the generated sounds.</summary>
        protected override void UnloadContent()
        {
            _audio?.Dispose();
            _audio = null;
            base.UnloadContent();
        }

        /// <summary>
        /// STATE PATTERN: Switches the current game state.
        /// This single method controls all screen transitions. After the first state it does
        /// not switch at once: a TransitionState (DECORATOR) fades the old state out and the
        /// new one in. A change during a fade starts from the state that is on screen.
        /// </summary>
        public void ChangeState(IGameState newState)
        {
            if (_currentState == null || FadeSeconds <= 0f)
            {
                _currentState = newState;
                return;
            }

            var from = _currentState is TransitionState transition ? transition.Current : _currentState;
            _currentState = new TransitionState(from, newState, FadeSeconds, finished => _currentState = finished);
        }

        /// <summary>
        /// STRATEGY: Full game reset (from menu or after winning all levels).
        /// Resets to level 0 and starts fresh.
        /// </summary>
        public void ResetGame() => StartGameAt(1);

        /// <summary>
        /// Starts a new game at the given level (the level select screen). Same as ResetGame
        /// for level 1: stats clear, lives are refilled.
        /// </summary>
        public void StartGameAt(int levelNumber)
        {
            Events.Publish(new GameStarted()); // before the level loads, so GameStats clears first
            Levels.StartAtLevel(levelNumber);
            Hero.Reset(Levels.SpawnPoint);
            FocusCameraOnHero();
            UI.ShowLevelIntro();
            ChangeState(new PlayingState());
        }

        /// <summary>
        /// Gives the camera the size of the current level and puts it on the hero without
        /// smoothing. Call it after the level or the hero position changed at once
        /// (new level, restart, respawn).
        /// </summary>
        public void FocusCameraOnHero()
        {
            Camera.SetLevelSize(Levels.LevelWidth, Levels.LevelHeight);
            Camera.Snap(Hero.Bounds.Center.ToVector2());
        }

        /// <summary>
        /// STRATEGY: Restart current level only (after death).
        /// Keeps progress but resets hero state.
        /// </summary>
        public void RestartLevel()
        {
            Levels.ResetLevel(false); // false = stay on current level
            Hero.Reset(Levels.SpawnPoint);
            FocusCameraOnHero();
            UI.ShowLevelIntro();
            ChangeState(new PlayingState());
        }

        /// <summary>
        /// Update: Called 60 times per second. Delegates to current state.
        /// OCP in action: Adding new states doesn't require modifying this method.
        /// </summary>
        protected override void Update(GameTime gameTime)
        {
            // Windowed/fullscreen: F11 flips the setting, and the window follows the setting (also when
            // the settings menu changed it). Not in capture mode, which always runs 800x480 windowed.
            if (_capture == null)
            {
                if (IsActive && IsFullscreenTogglePressed())
                {
                    Settings.Fullscreen = !Settings.Fullscreen;
                    Progress.SaveSettings();
                }

                if (Settings.Fullscreen != _graphics.IsFullScreen)
                {
                    SetFullscreen(Settings.Fullscreen);
                    UpdateScaleMatrix();
                }
            }

            // Capture mode: one Update per Draw, so every screenshot shows its own frame
            if (_capture == null || _capture.BeginFrame(this))
            {
                // One input read per frame; Esc is handled per state (pause in PlayingState, quit in StartState)
                _input.Poll();
                PressedKey = _capture == null ? _keyCapture.Poll() : null;

                // M mutes and unmutes in every state (not while the CONTROLS screen waits for a key to bind)
                if (Input.MutePressed && !IsWaitingForKey())
                {
                    Settings.Muted = !Settings.Muted;
                    Progress.SaveSettings();
                }
                _audio?.Update();

                // STATE PATTERN: Delegate update to current state
                // Game1 doesn't know or care WHAT the state is doing
                _currentState.Update(this, gameTime);
            }

            base.Update(gameTime);
        }

        // True while the CONTROLS screen listens for a key: that key must not also toggle the mute
        private bool IsWaitingForKey()
        {
            var shown = _currentState is TransitionState transition ? transition.Current : _currentState;
            return shown is IKeyListener { IsListening: true };
        }

        /// <summary>
        /// Draw: Called after Update. Renders the game with scaling applied.
        /// Passes 'this' (as IGameContext) to the state for dependency access.
        /// </summary>
        protected override void Draw(GameTime gameTime)
        {
            if (_capture != null)
                _capture.Draw(this, DrawScene);
            else
                DrawScene(ScaleMatrix);

            base.Draw(gameTime);
        }

        /// <summary>Draws the current state with the given transform (screen scale, or identity for capture).</summary>
        private void DrawScene(Matrix transform)
        {
            GraphicsDevice.Clear(Color.Black);
            ViewTransform = transform;

            // Apply scaling matrix for resolution independence
            _spriteBatch.Begin(transformMatrix: transform);

            // STATE PATTERN: Delegate drawing to current state
            _currentState.Draw(this, _spriteBatch);

            _spriteBatch.End();
        }
    }
}