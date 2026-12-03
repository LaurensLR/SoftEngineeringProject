using System;

namespace CherryCollector.Systems.Events
{
    /// <summary>
    ///   IEventBus INTERFACE - TYPED PUBLISH / SUBSCRIBE
    ///   PURPOSE:
    ///   Lets game objects announce that something happened (a cherry was taken, an enemy
    ///   was stomped) without knowing who listens. Sound, particles and statistics subscribe
    ///   to the event types they care about.
    ///   DESIGN PATTERNS APPLIED:
    ///   [OBSERVER] Publishers and subscribers only share the event type, not each other.
    ///   SOLID PRINCIPLES APPLIED:
    ///   [D] Entities depend on this interface, not on GameEvents or on any subscriber.
    /// </summary>
    public interface IEventBus
    {
        /// <summary>Calls every handler subscribed to <typeparamref name="T"/>.</summary>
        void Publish<T>(T evt);

        /// <summary>Calls <paramref name="handler"/> for every published <typeparamref name="T"/>.</summary>
        void Subscribe<T>(Action<T> handler);

        /// <summary>Stops <paramref name="handler"/> from being called (the same delegate that was subscribed).</summary>
        void Unsubscribe<T>(Action<T> handler);
    }
}
