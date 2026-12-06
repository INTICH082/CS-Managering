using System;
using System.Collections.Generic;

namespace CSManager.Core.Events
{
    public interface IDomainEventBus
    {
        IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IDomainEvent;
        void Publish<TEvent>(TEvent domainEvent) where TEvent : IDomainEvent;
        void Clear();
    }

    /// <summary>
    /// Synchronous, deterministic in-memory event bus decoupling simulation subsystems and presentation.
    /// </summary>
    public sealed class DomainEventBus : IDomainEventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>();

        public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IDomainEvent
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            Type eventType = typeof(TEvent);
            if (!_handlers.TryGetValue(eventType, out List<Delegate> list))
            {
                list = new List<Delegate>();
                _handlers[eventType] = list;
            }

            list.Add(handler);
            return new Subscription(() => Unsubscribe(eventType, handler));
        }

        public void Publish<TEvent>(TEvent domainEvent) where TEvent : IDomainEvent
        {
            if (domainEvent == null)
            {
                throw new ArgumentNullException(nameof(domainEvent));
            }

            Type eventType = typeof(TEvent);
            if (!_handlers.TryGetValue(eventType, out List<Delegate> list) || list.Count == 0)
            {
                return;
            }

            // Copy to snapshot so handlers can safely subscribe/unsubscribe during dispatch
            Delegate[] snapshot = list.ToArray();
            for (int i = 0; i < snapshot.Length; i++)
            {
                ((Action<TEvent>)snapshot[i]).Invoke(domainEvent);
            }
        }

        public void Clear()
        {
            _handlers.Clear();
        }

        private void Unsubscribe(Type eventType, Delegate handler)
        {
            if (_handlers.TryGetValue(eventType, out List<Delegate> list))
            {
                list.Remove(handler);
            }
        }

        private sealed class Subscription : IDisposable
        {
            private Action _onDispose;

            public Subscription(Action onDispose)
            {
                _onDispose = onDispose;
            }

            public void Dispose()
            {
                _onDispose?.Invoke();
                _onDispose = null;
            }
        }
    }
}
