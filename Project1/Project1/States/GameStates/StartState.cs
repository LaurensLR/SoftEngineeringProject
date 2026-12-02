using CherryCollector.Core;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.States.GameStates
{
    /// <summary>
    ///      StartState CLASS - MAIN MENU SCREEN      
    ///   PURPOSE:
    ///   Represents the main menu state of the game. Displays the title and      
    ///   provides buttons to start the game, toggle difficulty, or quit.   
    ///   STATE TRANSITIONS:     
    ///     StartState → [START clicked] → PlayingState    
    ///     StartState → [LEVEL SELECT clicked] → LevelSelectState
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
        private readonly Button _levelSelectButton;
        private readonly Button _hardcoreButton;
        private readonly Button _quitButton;
        private readonly SpriteFont _font;

        // DEBOUNCE - Prevents accidental clicks during state transitions
        private float _inputDelay = 0.5f;

        /// <summary>
        /// Creates the menu state with all UI buttons.
        /// </summary>
        public StartState(SpriteFont font)
        {
            _font = font;

            // Create buttons at specific screen positions (800x480 virtual coordinates)
            _startButton = new Button(new Rectangle(325, 200, 150, 40), "START", font, Color.White);
            _levelSelectButton = new Button(new Rectangle(290, 250, 220, 40), "LEVEL SELECT", font, Color.White);
            _hardcoreButton = new Button(new Rectangle(290, 300, 220, 40), "HARDCORE: OFF", font, Color.White);
            _quitButton = new Button(new Rectangle(325, 350, 150, 40), "QUIT", font, Color.White);
        }

        /// <summary>
        /// Updates menu state: handles button clicks with debounce protection.
        /// </summary>
        public void Update(IGameContext context, GameTime gameTime)
        {
            // Back (Esc) on the main menu quits. It is an edge, so a key still held from a previous screen is ignored.
            if (context.Input.Back)
            {
                context.Exit();
                return;
            }

            // DEBOUNCE: Wait before accepting input
            if (_inputDelay > 0)
            {
                _inputDelay -= (float)gameTime.ElapsedGameTime.TotalSeconds;
                return;
            }

            // Sync button text with actual game state
            _hardcoreButton.Text = context.Settings.Hardcore ? "HARDCORE: ON" : "HARDCORE: OFF";

            // START: Begin new game
            if (_startButton.IsClicked(context.ScaleMatrix, context.Events))
            {
                context.ResetGame();
            }

            // LEVEL SELECT: Pick a level from the saved progress
            if (_levelSelectButton.IsClicked(context.ScaleMatrix, context.Events))
            {
                context.ChangeState(new LevelSelectState(_font, context.Levels.LevelCount));
                return;
            }

            // HARDCORE: Toggle difficulty
            if (_hardcoreButton.IsClicked(context.ScaleMatrix, context.Events))
            {
                context.Settings.Hardcore = !context.Settings.Hardcore;
                _inputDelay = 0.2f; // Prevent rapid toggling
            }

            // QUIT: Exit application
            if (_quitButton.IsClicked(context.ScaleMatrix, context.Events))
            {
                context.Exit();
            }
        }

        /// <summary>
        /// Draws the menu: title and all buttons.
        /// </summary>
        public void Draw(IGameContext context, SpriteBatch spriteBatch)
        {
            // Draw centered title
            string title = "Cherry dungeons";
            const float titleScale = 2f;
            Vector2 titleSize = _font.MeasureString(title) * titleScale;
            Vector2 titlePosition = new Vector2(400 - (titleSize.X / 2), 90);
            spriteBatch.DrawString(_font, title, titlePosition, Color.Red, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);

            // Controls hint at the bottom
            string hint = "ARROWS/WASD MOVE - UP/W/SPACE JUMP - ESC PAUSE - M MUTE";
            Vector2 hintSize = _font.MeasureString(hint);
            spriteBatch.DrawString(_font, hint, new Vector2(400 - hintSize.X / 2, 440), Color.LightGray);

            // Draw all buttons
            _startButton.Draw(spriteBatch);
            _levelSelectButton.Draw(spriteBatch);
            _hardcoreButton.Draw(spriteBatch);
            _quitButton.Draw(spriteBatch);
        }
    }
}
