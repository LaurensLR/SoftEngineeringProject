using System;
using System.IO;
using System.Text.Json;

namespace CherryCollector.Systems.Save
{
    /// <summary>
    ///   FileSaveStore CLASS - THE SAVE FILE ON DISK
    ///   PURPOSE:
    ///   Keeps SaveData as JSON in a file, by default %AppData%/CherryDungeons/save.json.
    ///   The path can be given, so tests use a temporary folder.
    ///   RULES:
    ///     • A missing file gives default data
    ///     • A file that is not valid JSON is copied to save.json.bak (kept for the player to look
    ///       at) and default data is used; the next save replaces it
    ///     • A file that cannot be read (locked, no access) also gives defaults
    ///     • Saving is atomic: the JSON is written to save.json.tmp first and then swapped in,
    ///       so a crash while writing never leaves a half file
    ///     • A write that fails is ignored; losing one save must not crash the game
    /// </summary>
    public class FileSaveStore : ISaveStore
    {
        private readonly string _path;

        /// <param name="path">The save file; null = %AppData%/CherryDungeons/save.json.</param>
        public FileSaveStore(string path = null)
        {
            _path = path ?? DefaultPath;
        }

        /// <summary>%AppData%/CherryDungeons/save.json</summary>
        public static string DefaultPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CherryDungeons", "save.json");

        public SaveData Load()
        {
            if (!File.Exists(_path)) return new SaveData();

            try
            {
                return SaveSerializer.Deserialize(File.ReadAllText(_path));
            }
            catch (JsonException)
            {
                KeepBackupOfDamagedFile();
                return new SaveData();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return new SaveData();
            }
        }

        public void Save(SaveData data)
        {
            try
            {
                string folder = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);

                string temp = _path + ".tmp";
                File.WriteAllText(temp, SaveSerializer.Serialize(data)); // UTF-8 without BOM

                if (File.Exists(_path)) File.Replace(temp, _path, null);
                else File.Move(temp, _path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // The game goes on without this save
            }
        }

        private void KeepBackupOfDamagedFile()
        {
            try
            {
                File.Copy(_path, _path + ".bak", overwrite: true);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // No backup, the defaults still work
            }
        }
    }
}
