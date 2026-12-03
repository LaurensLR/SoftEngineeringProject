namespace CherryCollector.Systems.Input
{
    /// <summary>
    /// Turns "is the button down" into "did it go down since the last call" (edge detection).
    /// A reader keeps one per button and calls it once per frame. A button that is already
    /// down at the first call does not count as a press.
    /// </summary>
    public struct PressDetector
    {
        private bool _wasDown;
        private bool _initialized;

        /// <returns>True only on the first call where <paramref name="isDown"/> is true after a false.</returns>
        public bool Update(bool isDown)
        {
            if (!_initialized)
            {
                _initialized = true;
                _wasDown = isDown;
                return false;
            }

            bool pressed = isDown && !_wasDown;
            _wasDown = isDown;
            return pressed;
        }
    }
}
