using CherryCollector.Core;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.States.GameStates
{
    /// <summary>
    ///           GameOverState CLASS - DEATH SCREEN
    ///   PURPOSE:     
    ///   Displayed when the player loses all lives. Offers options to retry the     
    ///   current level or rage quit the game entirely.
    ///   STATE TRANSITIONS:
    ///     GameOverState → [RETRY clicked / confirmed]→ PlayingState (same level)
    ///     GameOverState → [QUIT clicked]   → Exit game    
    ///   DESIGN PATTERNS APPLIED:
    ///   [STATE PATTERN - Concrete State]    
    ///   Encapsulates death screen behavior. Game1 simply calls Update/Draw
    ///   without knowing this is a "game over" situation.    
    ///   SOLID PRINCIPLES APPLIED:       
    ///   [S] Single Responsibility Principle (SRP):    
    ///       This class ONLY handles:      
    ///       - Displaying the game over screen  
    ///       - Processing retry/quit (mouse, keyboard or pad through ButtonMenu)
    ///   KEY DIFFERENCE FROM ResetGame():
    ///   RestartLevel() keeps the current level index - player doesn't lose
    ///   progress to earlier levels. Only the hero resets (lives refilled).
    /// </summary>
    public class GameOverState : IGameState
    {
        // UI COMPONENTS
        private readonly ButtonMenu _menu;
        private const int Retry = 0, RageQuit = 1;
        private readonly SpriteFont _font;

        /// <summary>
        /// Creates the game over screen with retry and quit buttons.
        /// </summary>
        public GameOverState(SpriteFont font)
        {
            _font = font;
            // Space and pad A also jump: Confirm waits a moment so a player still mashing jump does not retry by accident
            _menu = new ButtonMenu(0.5f,
                new Button(new Rectangle(325, 220, 150, 40), "RETRY", font, Color.White),
                new Button(new Rectangle(325, 280, 150, 40), "RAGE QUIT", font, Color.White));
        }

        /// <summary>
        /// Handles button clicks on the game over screen.
        /// </summary>
        public void Update(IGameContext context, GameTime gameTime)
        {
            switch (_menu.Update(context, (float)gameTime.ElapsedGameTime.TotalSeconds))
            {
                case Retry: // restart the current level only (keeps progress)
                    context.RestartLevel();
                    break;
                case RageQuit: // close the game
                    context.Exit();
                    break;
            }
        }

        /// <summary>
        /// Draws the game over screen with title and buttons.
        /// </summary>
        public void Draw(IGameContext context, SpriteBatch spriteBatch)
        {
            spriteBatch.DrawString(_font, "GAME OVER", new Vector2(345, 180), Color.Red);
            _menu.Draw(spriteBatch);
        }
    }
}
