namespace CherryCollector.Systems.Save
{
    /// <summary>
    ///   InMemorySaveStore CLASS - A SAVE THAT NEVER LEAVES THE PROCESS
    ///   PURPOSE:
    ///   An ISaveStore for the unit tests and capture mode. It keeps the data as JSON text, so
    ///   Load and Save hand out copies (changing a loaded SaveData does not change the store,
    ///   like a real file). Optionally starts with data, e.g. fake best times for a screenshot.
    /// </summary>
    public class InMemorySaveStore : ISaveStore
    {
        private string _json;

        /// <param name="initial">The data the store starts with; null = empty (defaults).</param>
        public InMemorySaveStore(SaveData initial = null)
        {
            if (initial != null) _json = SaveSerializer.Serialize(initial);
        }

        /// <summary>How many times Save was called.</summary>
        public int SaveCount { get; private set; }

        public SaveData Load() => _json == null ? new SaveData() : SaveSerializer.Deserialize(_json);

        public void Save(SaveData data)
        {
            _json = SaveSerializer.Serialize(data);
            SaveCount++;
        }
    }
}
