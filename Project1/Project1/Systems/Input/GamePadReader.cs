using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace CherryCollector.Systems.Input
{
    /// <summary>
    ///   GamePadReader CLASS - GAMEPAD INPUT HANDLER
    ///   PURPOSE:
    ///   Reads one gamepad (the first by default): left stick or d-pad moves, A jumps (and
    ///   confirms), Start pauses, B goes back, Back (Select) mutes, stick or d-pad up/down move through menus.
    ///   With no pad connected every button reads as released, so it is safe to keep it
    ///   in a CompositeInputReader next to the keyboard.
    ///   DESIGN PATTERNS APPLIED:
    ///   [STRATEGY PATTERN - Concrete Strategy] Another IInputReader.
    ///   [ADAPTER PATTERN (partial)] Adapts GamePadState to InputState.
    /// </summary>
    public class GamePadReader : IInputReader
    {
        private const float Deadzone = 0.3f;

        private readonly PlayerIndex _player;
        private PressDetector _jump, _pause, _menuUp, _menuDown, _confirm, _back, _mute;

        public GamePadReader(PlayerIndex player = PlayerIndex.One)
        {
            _player = player;
        }

        /// <summary>Reads the pad now. Call once per frame (the pressed fields are edges).</summary>
        public InputState ReadInput()
        {
            var pad = GamePad.GetState(_player);
            bool connected = pad.IsConnected;

            float stickX = pad.ThumbSticks.Left.X;
            float stickY = pad.ThumbSticks.Left.Y;

            float x = 0;
            if (connected && (stickX < -Deadzone || pad.DPad.Left == ButtonState.Pressed)) x -= 1;
            if (connected && (stickX > Deadzone || pad.DPad.Right == ButtonState.Pressed)) x += 1;

            bool a = connected && pad.Buttons.A == ButtonState.Pressed;
            bool up = connected && (stickY > Deadzone || pad.DPad.Up == ButtonState.Pressed);
            bool down = connected && (stickY < -Deadzone || pad.DPad.Down == ButtonState.Pressed);

            return new InputState(
                x,
                a,
                _jump.Update(a),
                _pause.Update(connected && pad.Buttons.Start == ButtonState.Pressed),
                _menuUp.Update(up),
                _menuDown.Update(down),
                _confirm.Update(a),
                _back.Update(connected && pad.Buttons.B == ButtonState.Pressed),
                _mute.Update(connected && pad.Buttons.Back == ButtonState.Pressed));
        }
    }
}
