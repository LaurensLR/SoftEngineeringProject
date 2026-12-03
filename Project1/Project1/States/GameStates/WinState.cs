using CherryCollector.Core;
using CherryCollector.Systems.Events;
using CherryCollector.UI;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.States.GameStates
{
    /// <summary>
    ///          WinState CLASS - VICTORY SCREEN              
    ///   PURPOSE:      
    ///   Displays the victory screen when the player completes all levels: a table with the
    ///   time, deaths, cherries and golden cherries of every level played (WinSummary), a
    ///   NEW BEST tag where the time beat the saved best, and a total row.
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
        private readonly ButtonMenu _menu;
        private const int Menu = 0, Quit = 1;
        private readonly SpriteFont _font;
        private List<WinRow> _rows; // built on the first frame, when the context is known

        // Table columns (virtual pixels) and rows
        private const int LevelX = 90, TimeX = 230, DeathsX = 330, CherriesX = 440, GoldenX = 575, NewBestX = 650;
        private const int HeaderY = 80, FirstRowY = 106, MaxRowStep = 24, RowsHeight = 288;

        public WinState(SpriteFont font)
        {
            _font = font;
            // Side by side, so left/right (and up/down) move the focus for keys and pad
            _menu = new ButtonMenu(0.5f,
                new Button(new Rectangle(240, 410, 150, 40), "MENU", font, Color.Green),
                new Button(new Rectangle(410, 410, 150, 40), "QUIT", font, Color.White))
            { LeftRightMovesFocus = true };
        }

        public void Update(IGameContext context, GameTime gameTime)
        {
            _rows ??= WinSummary.Build(context.Stats, context.Progress);

            switch (_menu.Update(context, (float)gameTime.ElapsedGameTime.TotalSeconds))
            {
                case Menu:
                    // Going back to the menu implies a full reset next time we play.
                    context.Events.Publish(new ReturnedToMenu());
                    context.ChangeState(new StartState(context.Font));
                    break;
                case Quit:
                    context.Exit();
                    break;
            }
        }

        public void Draw(IGameContext context, SpriteBatch spriteBatch)
        {
            _rows ??= WinSummary.Build(context.Stats, context.Progress);

            spriteBatch.DrawString(_font, "YOU WIN!", new Vector2(355, 14), Color.Gold);

            string summary = $"ALL {context.Levels.LevelCount} LEVELS CLEARED" + (context.Settings.Hardcore ? " - HARDCORE" : "");
            Vector2 summarySize = _font.MeasureString(summary);
            spriteBatch.DrawString(_font, summary, new Vector2(400 - summarySize.X / 2, 46), Color.White);

            DrawTable(spriteBatch);

            _menu.Draw(spriteBatch);
        }

        // Header, one row per level and the total row (a line above it)
        private void DrawTable(SpriteBatch spriteBatch)
        {
            DrawRow(spriteBatch, HeaderY, Color.Gray, "LEVEL", "TIME", "DEATHS", "CHERRIES", "GOLD", "");

            int rowStep = System.Math.Min(MaxRowStep, RowsHeight / _rows.Count); // tighter when there are many levels
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                bool isTotal = i == _rows.Count - 1;
                int y = FirstRowY + i * rowStep + (isTotal ? 6 : 0);
                if (isTotal) PixelTexture.Fill(spriteBatch, new Rectangle(LevelX, y - 4, 570, 2), Color.Gray);

                DrawRow(spriteBatch, y, isTotal ? Color.Gold : Color.White,
                    row.Level, row.Time, row.Deaths, row.Cherries, row.Golden, row.NewBest ? "NEW BEST" : "");
            }
        }

        private void DrawRow(SpriteBatch spriteBatch, int y, Color color,
            string level, string time, string deaths, string cherries, string golden, string newBest)
        {
            spriteBatch.DrawString(_font, level, new Vector2(LevelX, y), color);
            spriteBatch.DrawString(_font, time, new Vector2(TimeX, y), color);
            spriteBatch.DrawString(_font, deaths, new Vector2(DeathsX, y), color);
            spriteBatch.DrawString(_font, cherries, new Vector2(CherriesX, y), color);
            spriteBatch.DrawString(_font, golden, new Vector2(GoldenX, y), color);
            spriteBatch.DrawString(_font, newBest, new Vector2(NewBestX, y), Color.Yellow);
        }
    }
}
