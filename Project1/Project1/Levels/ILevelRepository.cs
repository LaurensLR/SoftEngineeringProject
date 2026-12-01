using System.Collections.Generic;

namespace CherryCollector.Levels
{
    /// <summary>
    ///   ILevelRepository INTERFACE - WHERE LEVEL MAPS COME FROM
    ///   PURPOSE:
    ///   Gives Level its raw maps (one string per row, one character per tile) without
    ///   saying where they are stored.
    ///   DESIGN PATTERNS APPLIED:
    ///   [REPOSITORY PATTERN] FileLevelRepository reads text files for the game,
    ///   InMemoryLevelRepository holds maps in code for tests.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [D] Level depends on this interface, not on files.
    ///   [O] A new source (network, database) is a new class; Level does not change.
    /// </summary>
    public interface ILevelRepository
    {
        /// <summary>All level maps in play order. Rows may have different lengths.</summary>
        IReadOnlyList<string[]> GetLevels();
    }
}
