using Microsoft.Xna.Framework;

namespace CherryCollector.Systems.Input
{
    /// <summary>
    ///   InputState STRUCT - ONE FRAME OF PLAYER INPUT
    ///   PURPOSE:
    ///   What the player wants this frame, independent of the device (keyboard, gamepad,
    ///   script). Readers produce it, Hero, PhysicsManager and the game states consume it.
    ///   DESIGN PATTERNS APPLIED:
    ///   [COMMAND] The state is a device-free description of the player's intent. Nothing
    ///   outside the readers knows which key or button caused it.
    ///   FIELDS:
    ///     MoveX       -1 (left) to +1 (right)
    ///     JumpHeld    jump key is down (a longer hold gives a higher jump)
    ///     JumpPressed jump key went down this frame (edge)
    ///     PausePressed, MenuUp, MenuDown, MenuLeft, MenuRight, Confirm, Back, MutePressed: went down this frame (edge)
    ///     DownHeld    down key is down
    ///     DropPressed down went down this frame (edge): drop through a one-way platform
    ///   Immutable value type: readers build a new one every frame.
    /// </summary>
    public readonly record struct InputState(
        float MoveX = 0f,
        bool JumpHeld = false,
        bool JumpPressed = false,
        bool PausePressed = false,
        bool MenuUp = false,
        bool MenuDown = false,
        bool Confirm = false,
        bool Back = false,
        bool MutePressed = false,
        bool DownHeld = false,
        bool DropPressed = false,
        bool MenuLeft = false,
        bool MenuRight = false)
    {
        /// <summary>Nothing pressed.</summary>
        public static InputState None => default;

        /// <summary>
        /// Merges two inputs: movement adds up (and is clamped to -1..1, so left on one device
        /// and right on the other cancel out), every button is pressed when either has it.
        /// </summary>
        public InputState CombineWith(InputState other)
        {
            return new InputState(
                MathHelper.Clamp(MoveX + other.MoveX, -1f, 1f),
                JumpHeld || other.JumpHeld,
                JumpPressed || other.JumpPressed,
                PausePressed || other.PausePressed,
                MenuUp || other.MenuUp,
                MenuDown || other.MenuDown,
                Confirm || other.Confirm,
                Back || other.Back,
                MutePressed || other.MutePressed,
                DownHeld || other.DownHeld,
                DropPressed || other.DropPressed,
                MenuLeft || other.MenuLeft,
                MenuRight || other.MenuRight);
        }
    }
}
