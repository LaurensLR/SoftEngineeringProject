using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace CherryCollector.Core
{
    /// <summary>
    ///   IWorldQuery INTERFACE - READ-ONLY VIEW OF THE LEVEL
    ///   PURPOSE:
    ///   Lets a game object ask questions about the solid world around it (walls,
    ///   floors) without knowing about LevelManager or the list of level objects.
    ///   HOW IT WORKS:
    ///     • LevelManager implements it and the factory hands it to objects that need it
    ///       (the Snail uses it for gravity and its wall/edge sensors)
    ///     • LevelManager.Update() can then call Update(GameTime) on every object
    ///       without any type checks
    ///   SOLID PRINCIPLES APPLIED:
    ///   [I] Interface Segregation Principle (ISP):
    ///       Objects get two small queries, not the whole level manager.
    ///   [D] Dependency Inversion Principle (DIP):
    ///       Enemies depend on this abstraction. Tests can pass a fake world.
    ///   [O] Open/Closed Principle (OCP):
    ///       A new enemy that needs the world takes an IWorldQuery. LevelManager
    ///       does not change.
    ///   IMPLEMENTED BY: LevelManager
    /// </summary>
    public interface IWorldQuery
    {
        /// <summary>True when a solid block overlaps the given area.</summary>
        bool IsSolidAt(Rectangle area);

        /// <summary>The bounds of every solid block that overlaps the given area.</summary>
        IEnumerable<Rectangle> SolidBlocksIn(Rectangle area);
    }
}
