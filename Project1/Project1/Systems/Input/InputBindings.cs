using Microsoft.Xna.Framework.Input;

namespace CherryCollector.Systems.Input
{
    /// <summary>
    ///   InputBindings CLASS - WHICH KEYS TRIGGER WHICH ACTION
    ///   PURPOSE:
    ///   The key list per action, read by KeyBoardReader. Keeping it apart from the reader
    ///   means key rebinding (backlog M4) only has to change this object.
    ///   Each action can have several keys (arrows and WASD at the same time).
    /// </summary>
    public class InputBindings
    {
        public Keys[] Left { get; set; } = { Keys.Left, Keys.A };
        public Keys[] Right { get; set; } = { Keys.Right, Keys.D };
        public Keys[] Jump { get; set; } = { Keys.Up, Keys.W, Keys.Space };
        public Keys[] Pause { get; set; } = { Keys.Escape, Keys.P };
        public Keys[] MenuUp { get; set; } = { Keys.Up, Keys.W };
        public Keys[] MenuDown { get; set; } = { Keys.Down, Keys.S };
        public Keys[] Confirm { get; set; } = { Keys.Enter };
        public Keys[] Back { get; set; } = { Keys.Escape };
        public Keys[] Mute { get; set; } = { Keys.M };
        public Keys[] Down { get; set; } = { Keys.Down, Keys.S };

        /// <summary>The standard controls from the README.</summary>
        public static InputBindings Default => new InputBindings();
    }
}
