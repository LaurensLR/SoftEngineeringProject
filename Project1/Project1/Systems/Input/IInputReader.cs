namespace CherryCollector.Systems.Input
{
    /// <summary>
    ///     IInputReader INTERFACE - INPUT ABSTRACTION
    ///   PURPOSE:
    ///   Defines a contract for reading player input as an InputState (movement, jump,
    ///   pause and menu actions), whatever device it comes from.
    ///   DESIGN PATTERNS APPLIED:
    ///   [STRATEGY PATTERN - Strategy Interface]
    ///   IInputReader is the Strategy interface that defines HOW input is read.
    ///   Concrete strategies:
    ///     - KeyBoardReader: keyboard, with keys from InputBindings
    ///     - GamePadReader: gamepad (stick, d-pad, buttons)
    ///     - ScriptedInputReader: playback of a script (capture mode)
    ///     - CompositeInputReader: merges other readers (keyboard + gamepad at once)
    ///   SOLID PRINCIPLES APPLIED:
    ///   [D] Dependency Inversion Principle (DIP):
    ///       Hero depends on the IInputReader abstraction, NOT on KeyBoardReader.
    ///       Input can be mocked for unit testing.
    ///   [O] Open/Closed Principle (OCP):
    ///       New input methods can be added without modifying Hero.
    ///   [I] Interface Segregation Principle (ISP):
    ///       IInputReader has only ONE method.
    ///   NOTE: "pressed" fields are edges, so a reader remembers the previous frame and
    ///   must be read once per frame. Game1 does that through PolledInput.
    /// </summary>
    public interface IInputReader
    {
        /// <summary>Reads the current input of this frame.</summary>
        InputState ReadInput();
    }
}
