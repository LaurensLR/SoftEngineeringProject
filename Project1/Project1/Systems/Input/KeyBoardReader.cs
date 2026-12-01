using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace CherryCollector.Systems.Input
{
    /// <summary>
    ///       KeyBoardReader CLASS - KEYBOARD INPUT HANDLER    
    ///   PURPOSE:   
    ///   Concrete implementation of IInputReader that reads from the keyboard.   
    ///   Translates keyboard key states into a direction vector for game use.
    ///   DESIGN PATTERNS APPLIED:
    ///   [STRATEGY PATTERN - Concrete Strategy]       
    ///   KeyBoardReader is a concrete implementation of the IInputReader strategy.  
    ///   The game can use this or swap in a different implementation.    
    ///   [ADAPTER PATTERN (partial)]       
    ///   Adapts MonoGame's keyboard API (KeyboardState, Keys enum) into the       
    ///   simple Vector2 format the game expects.    
    ///   SOLID PRINCIPLES APPLIED:    
    ///   [S] Single Responsibility Principle (SRP):     
    ///       KeyBoardReader ONLY reads keyboard input.   
    ///       Doesn't process input, move characters, or apply physics. 
    ///   [L] Liskov Substitution Principle (LSP):    
    ///       Can replace any IInputReader without changing calling code.    
    ///    PhysicsManager doesn't know or care that this is keyboard-specific.    
    ///   KEY MAPPINGS:
    ///   Current: Arrow keys or WASD to move (Left/A, Right/D), Up/W/Space to jump.
    ///   Y is 1 while a jump key is HELD; PhysicsManager detects the press edge.
    ///   Could be extended to support:
    ///     - Customizable key bindings
    ///     - Gamepad input (another IInputReader)
    /// </summary>
    public class KeyBoardReader : IInputReader
    {
        /// <summary>
        /// Reads current keyboard state and returns direction vector.
        /// ADAPTER: Converts MonoGame KeyboardState to Vector2.
        /// </summary>
        /// <returns>Direction vector based on arrow/WASD/Space key state</returns>
        public Vector2 ReadInput()
        {
            // Get current keyboard state from MonoGame
            var state = Keyboard.GetState();

            // HORIZONTAL INPUT
            float x = 0;
            if (state.IsKeyDown(Keys.Left) || state.IsKeyDown(Keys.A)) x -= 1;  // Left arrow / A = negative X
            if (state.IsKeyDown(Keys.Right) || state.IsKeyDown(Keys.D)) x += 1; // Right arrow / D = positive X
            // If both pressed, x = 0 (they cancel out)

            // VERTICAL INPUT (Jump)
            float y = 0;
            if (state.IsKeyDown(Keys.Up) || state.IsKeyDown(Keys.W) || state.IsKeyDown(Keys.Space)) y = 1; // Up / W / Space = jump held

            return new Vector2(x, y);
        }
    }
}