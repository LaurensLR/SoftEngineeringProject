namespace CherryCollector.Core
{
    /// <summary>
    ///   IStandable INTERFACE - A SURFACE THAT REACTS TO BEING STOOD ON
    ///   PURPOSE:
    ///   A solid block cannot see the hero standing on it: the hero's feet only touch the
    ///   top edge, and touching edges is not an overlap, so OnCollision never fires.
    ///   Hero therefore tells every IStandable under its feet once per frame.
    ///   HOW IT WORKS:
    ///     • Hero.Update looks at the objects directly below its feet after the physics step
    ///     • each IStandable there gets OnStoodOn()
    ///   SOLID PRINCIPLES APPLIED:
    ///   [I] Interface Segregation Principle (ISP):
    ///       One method. Plain tiles do not have to implement it.
    ///   [O] Open/Closed Principle (OCP):
    ///       A new "reacts when stood on" block needs no change in Hero.
    ///   IMPLEMENTED BY: CrumblingBlock
    /// </summary>
    public interface IStandable
    {
        /// <summary>Called every frame in which the hero stands on this object.</summary>
        void OnStoodOn();
    }
}
