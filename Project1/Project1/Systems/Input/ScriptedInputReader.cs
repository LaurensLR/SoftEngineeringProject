using System.Collections.Generic;

namespace CherryCollector.Systems.Input
{
    /// <summary>
    ///   ScriptedInputReader CLASS - INPUT FROM A FRAME TIMELINE
    ///   PURPOSE:
    ///   Plays back pre-recorded input instead of reading the keyboard, so the game
    ///   can be driven by a script (capture mode, automated demos).
    ///   Each entry says: "from frame N on, the input is (move, jump)". The entry with
    ///   the highest frame that is not later than the current frame is the active one.
    ///   DESIGN PATTERNS APPLIED:
    ///   [STRATEGY PATTERN - Concrete Strategy]
    ///   Another IInputReader next to KeyBoardReader. Hero never notices the swap.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only stores and replays a timeline; deciding the current frame is the
    ///       job of whoever owns the script (CaptureDirector).
    ///   [L] Fully substitutable for any other IInputReader.
    ///   [D] Hero depends on IInputReader, so no Hero change was needed.
    /// </summary>
    public class ScriptedInputReader : IInputReader
    {
        private readonly List<(int Frame, float Move, bool Jump)> _timeline = new();
        private PressDetector _jumpPress;

        /// <summary>The frame whose input ReadInput returns. Advanced by the script owner.</summary>
        public int Frame { get; set; }

        /// <summary>
        /// From <paramref name="frame"/> on the input is <paramref name="move"/> (-1/0/1) with
        /// jump held or not. Add entries in ascending frame order.
        /// </summary>
        public ScriptedInputReader At(int frame, float move, bool jump = false)
        {
            _timeline.Add((frame, move, jump));
            return this;
        }

        /// <summary>The active entry as an InputState. Call once per frame (JumpPressed is an edge).</summary>
        public InputState ReadInput()
        {
            float move = 0;
            bool jump = false;
            foreach (var entry in _timeline)
            {
                if (entry.Frame > Frame) break;
                move = entry.Move;
                jump = entry.Jump;
            }
            return new InputState(move, jump, _jumpPress.Update(jump));
        }
    }
}
