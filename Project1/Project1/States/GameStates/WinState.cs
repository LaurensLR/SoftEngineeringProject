using CherryCollector.Core;
using CherryCollector.Systems.Events;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.States.GameStates
{
    /// <summary>
    ///          WinState CLASS - VICTORY SCREEN              
    ///   PURPOSE:      
    ///   Displays the victory screen when the player completes all levels.           
    ///   Provides navigation options to return to menu or quit the game. 
    ///   DESIGN PATTERNS APPLIED:              
    ///   [STATE PATTERN - Concrete State]  
    ///   WinState is one of several IGameState implementations that Game1 can        
    ///   switch between. The game doesn't need complex if-else chains to handle    
    ///   different screens - it just delegates to the current state.      
    ///   STATE TRANSITIONS FROM WinState:        
    ///     WinState ──► StartState (via MENU button)     
    ///     WinState ──► [Application Exit] (via QUIT button)          
    ///   SOLID PRINCIPLES APPLIED:        
    ///   [S] Single Responsibility Principle (SRP):      
    ///       WinState ONLY handles victory screen display and navigation.            
    ///       It doesn't calculate scores, save progress, or manage game logic.       
    ///   [O] Open/Closed Principle (OCP):       
    ///       New victory features (animations, stats) can be added without           
    ///       modifying other game states or the Game1 class.         
    ///   [D] Dependency Inversion Principle (DIP):       
    ///       Game1 depends on IGameState abstraction, not concrete WinState.         
    ///       This allows easy addition of new states (credits, high scores, etc.).   
    /// </summary>
    public class WinState : IGameState
    {
        private readonly Button _menuButton;
        private readonly Button _quitButton;
        private readonly SpriteFont _font;

        public WinState(SpriteFont font)
        {
            _font = font;
            _menuButton = new Button(new Rectangle(325, 230, 150, 40), "MENU", font, Color.Green);
            _quitButton = new Button(new Rectangle(325, 280, 150, 40), "QUIT", font, Color.White);
        }

        public void Update(IGameContext context, GameTime gameTime)
        {
            if (_menuButton.IsClicked(context.ScaleMatrix, context.Events))
            {
                // Going back to the menu implies a full reset next time we play.
                context.Events.Publish(new ReturnedToMenu());
                context.ChangeState(new StartState(context.Font));
            }

            if (_quitButton.IsClicked(context.ScaleMatrix, context.Events))
            {
                context.Exit();
            }
        }

        public void Draw(IGameContext context, SpriteBatch spriteBatch)
        {
            spriteBatch.DrawString(_font, "YOU WIN!", new Vector2(355, 150), Color.Gold);

            string summary = $"ALL {context.Levels.LevelCount} LEVELS CLEARED";
            Vector2 summarySize = _font.MeasureString(summary);
            spriteBatch.DrawString(_font, summary, new Vector2(400 - summarySize.X / 2, 185), Color.White);

            // Golden cherries are optional: only mention them when the game had some
            int available = context.Stats.TotalGoldenCherriesAvailable;
            if (available > 0)
            {
                string golden = $"GOLDEN CHERRIES {context.Stats.TotalGoldenCherries}/{available}";
                Vector2 goldenSize = _font.MeasureString(golden);
                spriteBatch.DrawString(_font, golden, new Vector2(400 - goldenSize.X / 2, 205), Color.Gold);
            }

            _menuButton.Draw(spriteBatch);
            _quitButton.Draw(spriteBatch);
        }
    }
}
