namespace CherryCollector.States.GameStates
{
    /// <summary>
    /// A state that sometimes waits for the player to press any key (the CONTROLS screen
    /// while binding). Game1 asks it so that the key does not also trigger a global action,
    /// like M muting the sound.
    /// </summary>
    public interface IKeyListener
    {
        /// <summary>True while the state wants the next key press for itself.</summary>
        bool IsListening { get; }
    }
}
