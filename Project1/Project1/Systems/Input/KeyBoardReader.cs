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
    ///   Up/Down/W/S + Enter + Esc in menus, M mutes the sound).
    /// </summary>
    public class KeyBoardReader : IInputReader
    {
        private readonly InputBindings _bindings;
        private PressDetector _jump, _pause, _menuUp, _menuDown, _confirm, _back, _mute, _drop;

        public KeyBoardReader() : this(InputBindings.Default)
        {
        }

        public KeyBoardReader(InputBindings bindings)
        {
            _bindings = bindings;
        }

        /// <summary>Reads the keyboard now. Call once per frame (the pressed fields are edges).</summary>
        public InputState ReadInput()
        {
            var keys = Keyboard.GetState();

            float x = 0;
            if (IsDown(keys, _bindings.Left)) x -= 1;
            if (IsDown(keys, _bindings.Right)) x += 1; // both pressed: they cancel out

            bool jumpHeld = IsDown(keys, _bindings.Jump);
            bool downHeld = IsDown(keys, _bindings.Down);

            return new InputState(
                x,
                jumpHeld,
                _jump.Update(jumpHeld),
                _pause.Update(IsDown(keys, _bindings.Pause)),
                _menuUp.Update(IsDown(keys, _bindings.MenuUp)),
                _menuDown.Update(IsDown(keys, _bindings.MenuDown)),
                _confirm.Update(IsDown(keys, _bindings.Confirm)),
                _back.Update(IsDown(keys, _bindings.Back)),
                _mute.Update(IsDown(keys, _bindings.Mute)),
                downHeld,
                _drop.Update(downHeld));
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
