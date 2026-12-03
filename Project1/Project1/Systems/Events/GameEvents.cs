using System;
using System.Collections.Generic;

namespace CherryCollector.Systems.Events
{
    /// <summary>
    ///   GameEvents CLASS - THE EVENT BUS OF THE GAME
    ///   PURPOSE:
    ///   Default IEventBus: keeps a list of handlers per event type. Game1 creates one and
    ///   gives it to everything that publishes or subscribes.
    ///   DESIGN PATTERNS APPLIED:
    ///   [OBSERVER] Typed publish / subscribe, see IEventBus.
    ///   Handlers run in the order they subscribed, on the thread of the publisher. Publish
    ///   works on a copy of the handler list, so a handler may (un)subscribe while it runs.
    /// </summary>
    public class GameEvents : IEventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _handlers = new();

        public void Publish<T>(T evt)
        {
            if (!_handlers.TryGetValue(typeof(T), out var list)) return;

            foreach (var handler in list.ToArray())
            {
                ((Action<T>)handler)(evt);
            }
        }

        public void Subscribe<T>(Action<T> handler)
        {
            if (!_handlers.TryGetValue(typeof(T), out var list))
            {
                list = new List<Delegate>();
                _handlers[typeof(T)] = list;
            }
            list.Add(handler);
        }

        public void Unsubscribe<T>(Action<T> handler)
        {
            if (_handlers.TryGetValue(typeof(T), out var list))
            {
                list.Remove(handler);
            }
        }
    }
}
