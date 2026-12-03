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
    ///     StartState → [SETTINGS clicked] → SettingsState (BACK returns here)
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
    ///   CONTROLS:
    ///   Mouse, or the keyboard and gamepad through ButtonMenu (up/down moves the yellow focus,
    ///   Enter, Space or pad A activates). Esc or pad B moves to QUIT; a second press quits.
    ///   HARDCORE MODE:   
    ///   Toggles GameSettings.Hardcore, so a new game starts with 3 (normal) or
    ///   1 (hardcore) lives. With 1 life, one hit means instant game over!
    /// </summary>
    public class StartState : IGameState
    {
        // UI COMPONENTS - Buttons for user interaction
        private readonly Button _hardcoreButton;
        private readonly ButtonMenu _menu;
        private readonly SpriteFont _font;

        // DEBOUNCE - Prevents accidental clicks during state transitions
        private float _inputDelay = 0.5f;

        // Order of the buttons in the menu
        private const int Start = 0, LevelSelect = 1, Settings = 2, Hardcore = 3, Quit = 4;

        /// <summary>
        /// Creates the menu state with all UI buttons.
        /// </summary>
        public StartState(SpriteFont font)
        {
            _font = font;

            // Create buttons at specific screen positions (800x480 virtual coordinates)
            _hardcoreButton = new Button(new Rectangle(290, 292, 220, 38), "HARDCORE: OFF", font, Color.White);
            _menu = new ButtonMenu(0f,
                new Button(new Rectangle(325, 160, 150, 38), "START", font, Color.White),
                new Button(new Rectangle(290, 204, 220, 38), "LEVEL SELECT", font, Color.White),
                new Button(new Rectangle(310, 248, 180, 38), "SETTINGS", font, Color.White),
                _hardcoreButton,
                new Button(new Rectangle(325, 336, 150, 38), "QUIT", font, Color.White));
        }

        /// <summary>
        /// Updates menu state: handles button clicks with debounce protection.
        /// </summary>
        public void Update(IGameContext context, GameTime gameTime)
        {
            // Back (Esc) first moves to QUIT and only quits on a second press, so one stray press never closes the game.
            // It is an edge, so a key still held from a previous screen is ignored.
            if (context.Input.Back)
            {
                if (_menu.Selected == Quit) context.Exit();
                else _menu.Select(Quit);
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

            switch (_menu.Update(context, (float)gameTime.ElapsedGameTime.TotalSeconds))
            {
                case Start:
                    context.ResetGame();
                    break;
                case LevelSelect:
                    context.ChangeState(new LevelSelectState(_font, context.Levels.LevelCount));
                    break;
                case Settings:
                    context.ChangeState(new SettingsState(_font, this));
                    break;
                case Hardcore:
                    context.Settings.Hardcore = !context.Settings.Hardcore;
                    _inputDelay = 0.2f; // Prevent rapid toggling
                    break;
                case Quit:
                    context.Exit();
                    break;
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
            Vector2 titlePosition = new Vector2(400 - (titleSize.X / 2), 80);
            spriteBatch.DrawString(_font, title, titlePosition, Color.Red, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);

            // Controls hint at the bottom: two short lines (the keys can be changed under SETTINGS)
            CenteredText.Draw(spriteBatch, _font, "KEYS: ARROWS/WASD MOVE, SPACE JUMP, ESC PAUSE", 410, Color.LightGray);
            CenteredText.Draw(spriteBatch, _font, "PAD: STICK MOVE, A JUMP, START PAUSE, B BACK", 436, Color.LightGray);

            _menu.Draw(spriteBatch);
        }
    }
}
