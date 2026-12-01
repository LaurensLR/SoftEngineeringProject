using System;
using CherryCollector.Entities.World;
using CherryCollector.Levels;
using CherryCollector.States.GameStates;
using CherryCollector.Systems;
using CherryCollector.Systems.Capture;
using CherryCollector.Systems.Input;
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
    ///   4. Provides state transition methods (SetGameState, ResetGame, etc.)   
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
    ///     - States receive: Game1 reference (to access Hero, LevelManager, etc.)  
    ///   This makes testing easier and reduces coupling.          
    ///   [STRATEGY PATTERN]        
    ///   ResetGame() vs RestartLevel() - two different reset strategies:    
    ///     - ResetGame(): Full reset to level 0 (from menu or after winning), lives refilled    
    ///     - RestartLevel(): Keep current level, reset hero and refill lives (retry after game over)
    ///   Moving on to the next level keeps the lives (see PlayingState).   
    ///   SOLID PRINCIPLES APPLIED:       
    ///   [O] Open/Closed Principle (OCP):       
    ///       Game1 is OPEN for extension (add new states) but CLOSED for  
    ///       modification. Adding a PauseState doesn't require changing Update().  
    ///   [D] Dependency Inversion Principle (DIP):        
    ///       Game1 depends on abstractions (IGameState, IInputReader) not  
    ///       concrete implementations. Easy to swap KeyBoardReader for GamePad.   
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
    public class Game1 : Game
    {
        // MONOGAME CORE OBJECTS
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;

        // GAME OBJECTS - Public for state access (DI pattern)
        public Hero Hero { get; private set; }
        public LevelManager LevelManager { get; private set; }
        public UIManager UiManager { get; private set; }
        public SpriteFont Font { get; private set; }
        public GameSettings Settings { get; } = new GameSettings(); // menu options, e.g. hardcore

        // STATE PATTERN - Current game state (menu, playing, gameover, win)
        private IGameState _currentState;

        // SCREEN SCALING - Resolution independence
        public Matrix ScaleMatrix { get; private set; }

        /// <summary>Transform of the frame being drawn (screen scale, or identity in capture mode). Fixed UI uses it as is.</summary>
        public Matrix ViewTransform { get; private set; } = Matrix.Identity;

        /// <summary>Scrolls the level to follow the hero (virtual screen sized view).</summary>
        public Camera2D Camera { get; } = new Camera2D(VirtualWidth, VirtualHeight);
        private const int VirtualWidth = 800;
        private const int VirtualHeight = 480;
        private const int WindowedWidth = 1280;
        private const int WindowedHeight = 720;
        private bool _fullscreenKeyWasDown; // edge detection for F11 / Alt+Enter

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
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            Window.Title = "Cherry dungeons";

            if (capture != null)
            {
                _capture = new CaptureDirector(capture);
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
            SetFullscreen(true);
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
            var factory = DefaultObjects.CreateFactory(new LevelTextures(tile, spike, cherry, door, snail, bat));
            LevelManager = new LevelManager(factory, new FileLevelRepository());
            var collisionManager = new CollisionManager();
            var physicsManager = new PhysicsManager();

            // Create input strategy (STRATEGY PATTERN - keyboard, or the script in capture mode)
            IInputReader input = _capture != null ? _capture.Input : new KeyBoardReader();

            // Create hero with all dependencies injected
            Hero = new Hero(walk, idle, hurt, death, input, LevelManager, collisionManager, physicsManager, Settings);
            UiManager = new UIManager(Font, Hero, LevelManager);
            FocusCameraOnHero();

            // STATE PATTERN: Start with menu screen
            SetGameState(new StartState(Font));
        }

        /// <summary>
        /// STATE PATTERN: Switches the current game state.
        /// This single method controls all screen transitions.
        /// </summary>
        public void SetGameState(IGameState newState)
        {
            _currentState = newState;
        }

        /// <summary>
        /// STRATEGY: Full game reset (from menu or after winning all levels).
        /// Resets to level 0 and starts fresh.
        /// </summary>
        public void ResetGame()
        {
            LevelManager.ResetLevel(true);  // true = go back to level 0
            Hero.Reset(LevelManager.SpawnPoint);
            FocusCameraOnHero();
            UiManager.ShowLevelIntro();
            SetGameState(new PlayingState());
        }

        /// <summary>
        /// Gives the camera the size of the current level and puts it on the hero without
        /// smoothing. Call it after the level or the hero position changed at once
        /// (new level, restart, respawn).
        /// </summary>
        public void FocusCameraOnHero()
        {
            Camera.SetLevelSize(LevelManager.LevelWidth, LevelManager.LevelHeight);
            Camera.Snap(Hero.Bounds.Center.ToVector2());
        }

        /// <summary>
        /// STRATEGY: Restart current level only (after death).
        /// Keeps progress but resets hero state.
        /// </summary>
        public void RestartLevel()
        {
            LevelManager.ResetLevel(false); // false = stay on current level
            Hero.Reset(LevelManager.SpawnPoint);
            FocusCameraOnHero();
            UiManager.ShowLevelIntro();
            SetGameState(new PlayingState());
        }

        /// <summary>
        /// Update: Called 60 times per second. Delegates to current state.
        /// OCP in action: Adding new states doesn't require modifying this method.
        /// </summary>
        protected override void Update(GameTime gameTime)
        {
            // Windowed/fullscreen toggle (not in capture mode, which always runs 800x480 windowed)
            if (_capture == null && IsActive && IsFullscreenTogglePressed())
            {
                SetFullscreen(!_graphics.IsFullScreen);
                UpdateScaleMatrix();
            }

            // Capture mode: one Update per Draw, so every screenshot shows its own frame
            if (_capture == null || _capture.BeginFrame(this))
            {
                // Esc is handled per state (pause in PlayingState, quit in StartState)
                // STATE PATTERN: Delegate update to current state
                // Game1 doesn't know or care WHAT the state is doing
                _currentState.Update(this, gameTime);
            }

            base.Update(gameTime);
        }

        /// <summary>
        /// Draw: Called after Update. Renders the game with scaling applied.
        /// Passes 'this' to state for dependency access.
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