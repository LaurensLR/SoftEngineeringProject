using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CherryCollector.States.GameStates
{
    /// <summary>
    ///      StartState CLASS - MAIN MENU SCREEN      
    ///   PURPOSE:
    ///   Represents the main menu state of the game. Displays the title and      
    ///   provides buttons to start the game, toggle difficulty, or quit.   
    ///   STATE TRANSITIONS:     
    ///     StartState → [START clicked] → PlayingState    
    ///     StartState → [QUIT clicked]  → Exit game       
    ///   DESIGN PATTERNS APPLIED:       
    ///   [STATE PATTERN - Concrete State]       
    ///   This is one of the concrete implementations of IGameState.   
    ///   It fully encapsulates menu behavior, keeping Game1 clean.         
    ///   [DEBOUNCE PATTERN]      
    ///   _inputDelay prevents accidental double-clicks when transitioning:     
    ///     - On state entry: 0.5s delay before accepting input     
    ///     - After toggle: 0.2s delay prevents rapid-fire toggling     
    ///   SOLID PRINCIPLES APPLIED:   
    ///   [S] Single Responsibility Principle (SRP):     
    ///       This class ONLY handles main menu logic:       
    ///       - Drawing the menu     
    ///       - Processing menu button clicks     
    ///       - Transitioning to PlayingState  
    ///   HARDCORE MODE:   
    ///   Toggles GameSettings.Hardcore, so a new game starts with 3 (normal) or
    ///   1 (hardcore) lives. With 1 life, one hit means instant game over!
    /// </summary>
    public class StartState : IGameState
    {
        // UI COMPONENTS - Buttons for user interaction
        private readonly Button _startButton;
        private readonly Button _hardcoreButton;
        private readonly Button _quitButton;
        private readonly SpriteFont _font;

        // DEBOUNCE - Prevents accidental clicks during state transitions
        private float _inputDelay = 0.5f;
        private bool _escWasDown = Keyboard.GetState().IsKeyDown(Keys.Escape);

        /// <summary>
        /// Creates the menu state with all UI buttons.
        /// </summary>
        public StartState(SpriteFont font)
        {
            _font = font;

            // Create buttons at specific screen positions (800x480 virtual coordinates)
            _startButton = new Button(new Rectangle(325, 220, 150, 40), "START", font, Color.White);
            _hardcoreButton = new Button(new Rectangle(290, 280, 220, 40), "HARDCORE: OFF", font, Color.White);
            _quitButton = new Button(new Rectangle(325, 340, 150, 40), "QUIT", font, Color.White);
        }

        /// <summary>
        /// Updates menu state: handles button clicks with debounce protection.
        /// </summary>
        public void Update(Game1 game, GameTime gameTime)
        {
            // ESC on the main menu quits (edge detected, so a held key from a previous screen is ignored)
            bool escDown = Keyboard.GetState().IsKeyDown(Keys.Escape);
            bool escPressed = escDown && !_escWasDown;
            _escWasDown = escDown;
            if (escPressed)
            {
                game.Exit();
                return;
            }

            // DEBOUNCE: Wait before accepting input
            if (_inputDelay > 0)
            {
                _inputDelay -= (float)gameTime.ElapsedGameTime.TotalSeconds;
                return;
            }

            // Sync button text with actual game state
            _hardcoreButton.Text = game.Settings.Hardcore ? "HARDCORE: ON" : "HARDCORE: OFF";

            // START: Begin new game
            if (_startButton.IsClicked(game.ScaleMatrix))
            {
                game.ResetGame();
            }

            // HARDCORE: Toggle difficulty
            if (_hardcoreButton.IsClicked(game.ScaleMatrix))
            {
                game.Settings.Hardcore = !game.Settings.Hardcore;
                _inputDelay = 0.2f; // Prevent rapid toggling
            }

            // QUIT: Exit application
            if (_quitButton.IsClicked(game.ScaleMatrix))
            {
                game.Exit();
            }
        }

        /// <summary>
        /// Draws the menu: title and all buttons.
        /// </summary>
        public void Draw(Game1 game, SpriteBatch spriteBatch)
        {
            // Draw centered title
            string title = "Cherry dungeons";
            const float titleScale = 2f;
            Vector2 titleSize = _font.MeasureString(title) * titleScale;
            Vector2 titlePosition = new Vector2(400 - (titleSize.X / 2), 90);
            spriteBatch.DrawString(_font, title, titlePosition, Color.Red, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);

            // Controls hint at the bottom
            string hint = "ARROWS/WASD MOVE - UP/W/SPACE JUMP - ESC PAUSE";
            Vector2 hintSize = _font.MeasureString(hint);
            spriteBatch.DrawString(_font, hint, new Vector2(400 - hintSize.X / 2, 440), Color.LightGray);

            // Draw all buttons
            _startButton.Draw(spriteBatch);
            _hardcoreButton.Draw(spriteBatch);
            _quitButton.Draw(spriteBatch);
        }
    }
}
