using System.Text.Json;

namespace CherryCollector.Systems.Save
{
    /// <summary>
    ///   SaveSerializer CLASS - SAVEDATA TO JSON AND BACK
    ///   PURPOSE:
    ///   The one place that knows the JSON format (System.Text.Json, indented so a human can
    ///   read the file). Both stores use it, so the file and the in-memory copy always agree.
    ///   Deserialize throws a JsonException for text that is not a save, and returns data that
    ///   has been normalized.
    /// </summary>
    public static class SaveSerializer
    {
        private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

        public static string Serialize(SaveData data) => JsonSerializer.Serialize(data, Options);

        /// <exception cref="JsonException">The text is not valid JSON, has the wrong shape, or is "null".</exception>
        public static SaveData Deserialize(string json)
        {
            var data = JsonSerializer.Deserialize<SaveData>(json, Options)
                ?? throw new JsonException("The save file holds no data.");
            data.Normalize();
            return data;
        }
    }
}
