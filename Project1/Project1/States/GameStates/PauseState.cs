using CherryCollector.Core;
using CherryCollector.Systems.Events;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.States.GameStates
{
    /// <summary>
    ///          PauseState CLASS - PAUSE MENU OVERLAY
    ///   PURPOSE:
    ///   Freezes gameplay and shows a menu on top of the frozen game picture.
    ///   STATE TRANSITIONS:
    ///     PauseState -> [Esc / P / RESUME] -> the SAME PlayingState instance
    ///     PauseState -> [MENU]             -> StartState
    ///     PauseState -> [QUIT]             -> Exit game
    ///   DESIGN PATTERNS APPLIED:
    ///   [STATE PATTERN - Concrete State]
    ///   Added without touching Game1 (OCP): it only needs IGameState.
    ///   [MEMENTO-LIKE SUSPEND/RESUME]
    ///   The suspended PlayingState is kept by reference. Nothing is updated while
    ///   paused, so level, hero and timers are exactly as they were.
    ///   [DECORATOR-LIKE DRAWING]
    ///   Draw() delegates to the suspended state first, then adds a dark overlay.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only pause menu input and drawing.
    ///   [D] Depends on IGameState-style Update/Draw and Button, not on game internals.
    /// </summary>
    public class PauseState : IGameState
    {
        private readonly PlayingState _playingState;
        private readonly SpriteFont _font;
        private readonly Button _resumeButton;
        private readonly Button _menuButton;
        private readonly Button _quitButton;

        public PauseState(SpriteFont font, PlayingState playingState)
        {
            _font = font;
            _playingState = playingState;
            _resumeButton = new Button(new Rectangle(325, 200, 150, 40), "RESUME", font, Color.White);
            _menuButton = new Button(new Rectangle(325, 260, 150, 40), "MENU", font, Color.White);
            _quitButton = new Button(new Rectangle(325, 320, 150, 40), "QUIT", font, Color.White);
        }

        public void Update(IGameContext context, GameTime gameTime)
        {
            // PausePressed is an edge: the press that opened the pause menu is already used up
            if (context.Input.PausePressed || _resumeButton.IsClicked(context.ScaleMatrix, context.Events))
            {
                Resume(context);
                return;
            }

            if (_menuButton.IsClicked(context.ScaleMatrix, context.Events))
            {
                context.Events.Publish(new ReturnedToMenu()); // the music of the level stops
                context.ChangeState(new StartState(context.Font));
                return;
            }

            if (_quitButton.IsClicked(context.ScaleMatrix, context.Events))
            {
                context.Exit();
            }
        }

        private void Resume(IGameContext context)
        {
            context.ChangeState(_playingState);
        }

        public void Draw(IGameContext context, SpriteBatch spriteBatch)
        {
            // Frozen game picture, then darken it
            _playingState.Draw(context, spriteBatch);
            PixelTexture.Fill(spriteBatch, new Rectangle(0, 0, 800, 480), new Color(0, 0, 0, 160));

            string title = "PAUSED";
            Vector2 size = _font.MeasureString(title) * 2f;
            spriteBatch.DrawString(_font, title, new Vector2(400 - size.X / 2, 120), Color.White,
                0f, Vector2.Zero, 2f, SpriteEffects.None, 0f);

            _resumeButton.Draw(spriteBatch);
            _menuButton.Draw(spriteBatch);
            _quitButton.Draw(spriteBatch);
        }
    }
}
