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
    ///       (the Snail and the Frog use it for gravity and wall/edge sensors)
    ///     • LevelManager.Update() can then call Update(GameTime) on every object
    ///       without any type checks
    ///     • HeroCenter tells an enemy where the hero is (the Frog jumps towards it, the
    ///       Turret only shoots when it is near)
    ///     • Spawn lets an object put another object into the level (the Turret adds its
    ///       shots once, then reuses them)
    ///   SOLID PRINCIPLES APPLIED:
    ///   [I] Interface Segregation Principle (ISP):
    ///       Objects get a few small members, not the whole level manager. Spawn bends
    ///       this a little (a query that can also add), accepted so the factory keeps
    ///       handing out one world argument.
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

        /// <summary>The height of the level in pixels.</summary>
        int LevelHeight { get; }

        /// <summary>The center of the hero, updated by the hero every frame.</summary>
        Vector2 HeroCenter { get; }

        /// <summary>Adds an object to the level. It is updated and drawn from the next frame on.</summary>
        void Spawn(IGameObject obj);
    }
}
