using System;
using CherryCollector.Core;
using CherryCollector.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CherryCollector.States.GameStates
{
    /// <summary>
    ///   TransitionState CLASS - FADE BETWEEN TWO SCREENS
    ///   PURPOSE:
    ///   Fades out the old state to black, switches to the new state and fades it in again.
    ///   The first half of the duration is the fade out (the old state is drawn but not
    ///   updated, so it is frozen), the second half the fade in (the new state is updated
    ///   and drawn normally under the fading black). When it is done it hands the new
    ///   state to the callback, which makes it the current state.
    ///   DESIGN PATTERNS APPLIED:
    ///   [DECORATOR] A TransitionState is an IGameState that wraps two IGameStates and adds
    ///   the fade on top of their drawing. The states themselves know nothing about it.
    ///   [STATE PATTERN - Concrete State] Game1.ChangeState puts it in as the current state.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only decides which state is updated and drawn; the timing and the black
    ///       overlay are ScreenFade's (shared with the level to level fade in PlayingState).
    ///   [O] Fades come without changing any existing state (OCP).
    ///   [L] Can be used wherever an IGameState is expected.
    ///   Game1 skips it in capture mode (duration 0), so screenshots are not dark.
    /// </summary>
    public class TransitionState : IGameState
    {
        private readonly IGameState _from;
        private readonly IGameState _to;
        private readonly ScreenFade _fade;
        private readonly Action<IGameState> _onFinished;

        /// <param name="from">The state that fades out.</param>
        /// <param name="to">The state that fades in.</param>
        /// <param name="duration">Total seconds, fade out and fade in together.</param>
        /// <param name="onFinished">Called once with <paramref name="to"/> when the fade is done.</param>
        public TransitionState(IGameState from, IGameState to, float duration, Action<IGameState> onFinished)
        {
            _from = from;
            _to = to;
            _fade = new ScreenFade(duration);
            _onFinished = onFinished;
        }

        /// <summary>True in the first half, while the old state fades out.</summary>
        public bool IsFadingOut => _fade.IsFadingOut;

        /// <summary>The state that is on screen now: the old one first, the new one after the middle.</summary>
        public IGameState Current => IsFadingOut ? _from : _to;

        /// <summary>How black the screen is, 0 (clear) to 1 (black in the middle of the transition).</summary>
        public float Alpha => _fade.Alpha;

        public void Update(IGameContext context, GameTime gameTime)
        {
            _fade.Update((float)gameTime.ElapsedGameTime.TotalSeconds);

            if (_fade.IsDone)
            {
                _onFinished(_to); // nothing else touches this transition afterwards
                return;
            }

            // Only the new state runs, and only while it fades in. If it changes state itself,
            // Game1 replaces this transition and we are not called again.
            if (!IsFadingOut) _to.Update(context, gameTime);
        }

        public void Draw(IGameContext context, SpriteBatch spriteBatch)
        {
            Current.Draw(context, spriteBatch);
            _fade.Draw(spriteBatch);
        }
    }
}
