namespace CherryCollector.Core
{
    /// <summary>
    ///   ICollectable INTERFACE - AN ITEM THAT DISAPPEARS WHEN TAKEN
    ///   PURPOSE:
    ///   LevelManager removes every collected item after the update without knowing what
    ///   it is: a cherry, a golden cherry or a heart.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [O] Open/Closed Principle (OCP):
    ///       A new pickup implements this and LevelManager does not change.
    ///   IMPLEMENTED BY: Cherry, GoldenCherry, ExtraLife
    /// </summary>
    public interface ICollectable
    {
        /// <summary>True once the hero has taken the item; LevelManager then removes it.</summary>
        bool IsCollected { get; }
    }
}
