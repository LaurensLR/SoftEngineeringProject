using System.Collections.Generic;

namespace CherryCollector.Levels
{
    /// <summary>
    ///   InMemoryLevelRepository CLASS - LEVEL MAPS HELD IN CODE
    ///   PURPOSE:
    ///   An ILevelRepository that returns the maps it was given. Used by the unit tests,
    ///   so they need no files and stay independent of the real levels.
    /// </summary>
    public class InMemoryLevelRepository : ILevelRepository
    {
        private readonly List<string[]> _levels;

        public InMemoryLevelRepository(params string[][] levels)
        {
            _levels = new List<string[]>(levels);
        }

        public IReadOnlyList<string[]> GetLevels() => _levels;
    }
}
