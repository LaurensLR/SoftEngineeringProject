using System;
using Microsoft.Xna.Framework.Input;

namespace CherryCollector.Systems.Input
{
    /// <summary>
    ///   KeyCapture CLASS - WHICH KEY WENT DOWN THIS FRAME
    ///   PURPOSE:
    ///   Reports the first key that went down since the last Poll, whatever it is. The CONTROLS
    ///   screen uses it to learn the key the player wants to bind. It is an edge: a key that is
    ///   still held from before (like the Enter that started the rebind) is not reported again.
    ///   Game1 polls it once per frame and hands the result to the states (IGameContext.PressedKey).
    ///   The keyboard can be injected, so tests need no real keyboard.
    /// </summary>
    public sealed class KeyCapture
    {
        private readonly Func<KeyboardState> _readKeyboard;
        private KeyboardState _previous;
        private bool _initialized;

        public KeyCapture(Func<KeyboardState> readKeyboard = null)
        {
            _readKeyboard = readKeyboard ?? Keyboard.GetState;
        }

        /// <summary>The first newly pressed key, or null. Call once per frame.</summary>
        public Keys? Poll()
        {
            var now = _readKeyboard();
            if (!_initialized)
            {
                _initialized = true;
                _previous = now;
            }

            Keys? found = null;
            foreach (var key in now.GetPressedKeys())
            {
                if (_previous.IsKeyUp(key))
                {
                    found = key;
                    break;
                }
            }

            _previous = now;

            // Alt is for Alt+Enter (fullscreen) and Alt+Tab: never a key to bind
            if (now.IsKeyDown(Keys.LeftAlt) || now.IsKeyDown(Keys.RightAlt)) return null;
            return found;
        }
    }
}
