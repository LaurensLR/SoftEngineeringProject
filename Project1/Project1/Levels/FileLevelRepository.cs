using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace CherryCollector.Levels
{
    /// <summary>
    ///   FileLevelRepository CLASS - LEVELS FROM TEXT FILES
    ///   PURPOSE:
    ///   Reads level1.txt, level2.txt, ... from a folder. The files are sorted by their
    ///   number (level2 before level10), so adding level4.txt adds a level with no code
    ///   change. The map characters are described in Content/Levels/README.md.
    ///   FILE FORMAT:
    ///     • One line is one map row, one character is one tile
    ///     • Lines starting with ';' are comments
    ///     • Empty lines at the end are ignored
    ///   DESIGN PATTERNS APPLIED:
    ///   [REPOSITORY PATTERN] Level only sees ILevelRepository, not the files.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [S] Only finds, orders and reads level files. Parsing the maps is Level's job.
    ///   [O] New levels are new files, not new code.
    /// </summary>
    public class FileLevelRepository : ILevelRepository
    {
        private static readonly Regex LevelFile = new(@"^level(\d+)\.txt$", RegexOptions.IgnoreCase);

        private readonly string _directory;

        /// <summary>Where the build copies the level files: Content/Levels next to the game.</summary>
        public static string DefaultDirectory => Path.Combine(AppContext.BaseDirectory, "Content", "Levels");

        public FileLevelRepository() : this(DefaultDirectory)
        {
        }

        public FileLevelRepository(string directory)
        {
            _directory = directory;
        }

        public IReadOnlyList<string[]> GetLevels()
        {
            if (!Directory.Exists(_directory))
                throw new DirectoryNotFoundException($"Level folder not found: {_directory}");

            var levels = Directory.GetFiles(_directory)
                .Select(path => (Path: path, Match: LevelFile.Match(System.IO.Path.GetFileName(path))))
                .Where(file => file.Match.Success)
                .OrderBy(file => int.Parse(file.Match.Groups[1].Value))
                .Select(file => ReadMap(file.Path))
                .ToList();

            if (levels.Count == 0)
                throw new FileNotFoundException($"No level1.txt, level2.txt, ... found in {_directory}");

            return levels;
        }

        private static string[] ReadMap(string path)
        {
            var rows = File.ReadAllLines(path)
                .Where(line => !line.StartsWith(';'))
                .ToList();

            while (rows.Count > 0 && rows[^1].Trim().Length == 0)
                rows.RemoveAt(rows.Count - 1);

            return rows.ToArray();
        }
    }
}
