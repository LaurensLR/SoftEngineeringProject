using System;
using Microsoft.Xna.Framework.Input;

namespace CherryCollector.Systems.Input
{
    /// <summary>
    ///       KeyBoardReader CLASS - KEYBOARD INPUT HANDLER
    ///   PURPOSE:
    ///   Concrete implementation of IInputReader that reads from the keyboard.
    ///   Translates the keys of an InputBindings object into an InputState.
    ///   DESIGN PATTERNS APPLIED:
    ///   [STRATEGY PATTERN - Concrete Strategy]
    ///   KeyBoardReader is one implementation of the IInputReader strategy.
    ///   [ADAPTER PATTERN (partial)]
    ///   Adapts MonoGame's keyboard API (KeyboardState, Keys enum) into InputState.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only reads the keyboard. It doesn't process input, move characters or apply physics.
    ///   [L] Can replace any IInputReader without changing calling code.
    ///   KEY MAPPINGS:
    ///   Come from InputBindings (default: arrows/WASD move, Up/W/Space jump, Esc/P pause,
    ///   M mutes the sound). The player can rebind move, jump, down, pause and mute; the menus
    ///   always use arrows/WASD, Enter/Space and Esc. An Enter pressed with Alt held is not a
    ///   Confirm (also not when Alt is let go first), so Alt+Enter only toggles fullscreen.
    /// </summary>
    public class KeyBoardReader : IInputReader
    {
        private readonly InputBindings _bindings;
        private readonly Func<KeyboardState> _readKeyboard;
        private PressDetector _jump, _pause, _menuUp, _menuDown, _menuLeft, _menuRight, _confirm, _back, _mute, _drop;
        private bool _altConfirmBlocked; // Enter went down with Alt held (fullscreen toggle)

        public KeyBoardReader() : this(InputBindings.Default)
        {
        }

        /// <param name="bindings">The keys to read. The reader keeps this object, so a rebind works at once.</param>
        /// <param name="readKeyboard">Where the key state comes from; null = the real keyboard (tests pass a fake).</param>
        public KeyBoardReader(InputBindings bindings, Func<KeyboardState> readKeyboard = null)
        {
            _bindings = bindings;
            _readKeyboard = readKeyboard ?? Keyboard.GetState;
        }

        /// <summary>Reads the keyboard now. Call once per frame (the pressed fields are edges).</summary>
        public InputState ReadInput()
        {
            var keys = _readKeyboard();

            float x = 0;
            if (IsDown(keys, _bindings.Left)) x -= 1;
            if (IsDown(keys, _bindings.Right)) x += 1; // both pressed: they cancel out

            bool jumpHeld = IsDown(keys, _bindings.Jump);
            bool downHeld = IsDown(keys, _bindings.Down);

            // Alt+Enter is the fullscreen toggle (Game1), not a menu confirm: blocked until Enter is let go
            bool alt = keys.IsKeyDown(Keys.LeftAlt) || keys.IsKeyDown(Keys.RightAlt);
            bool confirmDown = IsDown(keys, _bindings.Confirm);
            if (alt && confirmDown) _altConfirmBlocked = true;
            else if (!confirmDown) _altConfirmBlocked = false;
            bool confirmHeld = confirmDown && !_altConfirmBlocked;

            return new InputState(
                x,
                jumpHeld,
                _jump.Update(jumpHeld),
                _pause.Update(IsDown(keys, _bindings.Pause)),
                _menuUp.Update(IsDown(keys, _bindings.MenuUp)),
                _menuDown.Update(IsDown(keys, _bindings.MenuDown)),
                _confirm.Update(confirmHeld),
                _back.Update(IsDown(keys, _bindings.Back)),
                _mute.Update(IsDown(keys, _bindings.Mute)),
                downHeld,
                _drop.Update(downHeld),
                _menuLeft.Update(IsDown(keys, _bindings.MenuLeft)),
                _menuRight.Update(IsDown(keys, _bindings.MenuRight)));
        }

        private static bool IsDown(KeyboardState keys, Keys[] bound)
        {
            foreach (var key in bound)
            {
                if (keys.IsKeyDown(key)) return true;
            }
            return false;
        }
    }
}
