namespace CherryCollector.Systems.Input
{
    /// <summary>
    ///   PolledInput CLASS - ONE READ PER FRAME, SHARED BY EVERYONE
    ///   PURPOSE:
    ///   The "pressed" fields of InputState are edges, so the real reader may only be read
    ///   once per frame. Game1 calls Poll() once at the start of the frame; after that Hero,
    ///   the states and everyone else read the same InputState through ReadInput() or Current.
    ///   DESIGN PATTERNS APPLIED:
    ///   [DECORATOR / PROXY] Wraps an IInputReader and is an IInputReader itself.
    /// </summary>
    public class PolledInput : IInputReader
    {
        private readonly IInputReader _source;

        public PolledInput(IInputReader source)
        {
            _source = source;
        }

        /// <summary>The input of the last Poll (nothing pressed before the first one).</summary>
        public InputState Current { get; private set; }

        /// <summary>Reads the wrapped reader. Call exactly once per frame.</summary>
        public void Poll()
        {
            Current = _source.ReadInput();
        }

        public InputState ReadInput() => Current;
    }
}
