namespace CherryCollector.Systems.Save
{
    /// <summary>
    ///   ISaveStore INTERFACE - WHERE THE SAVE DATA LIVES
    ///   PURPOSE:
    ///   Loads and saves one SaveData. The game only depends on this interface.
    ///   DESIGN PATTERNS APPLIED:
    ///   [REPOSITORY] Hides whether the data is in a file or in memory, like ILevelRepository does for maps.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [D] ProgressTracker depends on this abstraction, so tests and capture mode use
    ///       InMemorySaveStore and never touch the real save file.
    ///   [L] Load never throws: a missing or damaged save gives default data.
    ///   IMPLEMENTED BY: FileSaveStore, InMemorySaveStore
    /// </summary>
    public interface ISaveStore
    {
        /// <summary>The saved data, or defaults when there is none or it cannot be read.</summary>
        SaveData Load();

        /// <summary>Stores the data. Failing to write is not an error for the player (the game goes on).</summary>
        void Save(SaveData data);
    }
}
