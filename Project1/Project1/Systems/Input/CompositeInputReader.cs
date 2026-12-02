using System.Collections.Generic;

namespace CherryCollector.Systems.Input
{
    /// <summary>
    ///   CompositeInputReader CLASS - SEVERAL READERS AS ONE
    ///   PURPOSE:
    ///   Reads every wrapped reader and merges the results with InputState.CombineWith, so
    ///   keyboard and gamepad work at the same time (backlog M5).
    ///   DESIGN PATTERNS APPLIED:
    ///   [COMPOSITE] A CompositeInputReader is an IInputReader made of IInputReaders; Game1
    ///   and Hero treat it like any single reader.
    ///   [STRATEGY PATTERN - Concrete Strategy]
    /// </summary>
    public class CompositeInputReader : IInputReader
    {
        private readonly List<IInputReader> _readers;

        public CompositeInputReader(params IInputReader[] readers)
        {
            _readers = new List<IInputReader>(readers);
        }

        public InputState ReadInput()
        {
            InputState merged = InputState.None;
            foreach (var reader in _readers)
            {
                merged = merged.CombineWith(reader.ReadInput());
            }
            return merged;
        }
    }
}
