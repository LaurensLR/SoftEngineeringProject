using Microsoft.Xna.Framework;

namespace CherryCollector.Core
{
    /// <summary>
    ///   ICarrier INTERFACE - A SURFACE THAT MOVES ANYTHING STANDING ON IT
    ///   PURPOSE:
    ///   A moving platform changes position in whole pixels each frame. Hero reads that
    ///   change and moves along with it, so the hero stays on the platform.
    ///   HOW IT WORKS:
    ///     • the platform updates first (LevelManager.Update) and records how many pixels
    ///       its Bounds moved this frame in Delta
    ///     • Hero.Update moves by the Delta of the carrier it stood on last frame
    ///       (PhysicsManager.Carry: a wall stops the hero) before its own physics step
    ///     • whole pixels only: the hero keeps its exact height above the platform
    ///   SOLID PRINCIPLES APPLIED:
    ///   [I] Interface Segregation Principle (ISP):
    ///       Hero knows "something moves me", not what a MovingPlatform is.
    ///   IMPLEMENTED BY: MovingPlatform
    /// </summary>
    public interface ICarrier
    {
        /// <summary>The pixels this object moved during the last Update.</summary>
        Point Delta { get; }
    }
}
