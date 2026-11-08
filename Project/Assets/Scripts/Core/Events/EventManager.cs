using System;
using System.Collections.Generic;

public class EventManager : IEventPublisher, IEventSubscriber
{
    private readonly Dictionary<Type, Delegate> _subscribers = new();

    public IDisposable Subscribe<T>(Action<T> action)
    {
        if (action == null) throw new ArgumentNullException(nameof(action));
        _subscribers.TryGetValue(typeof(T), out var subscribers);
        _subscribers[typeof(T)] = Delegate.Combine(subscribers, action);
        return new Subscription(() => Unsubscribe(action));
    }

    public void Unsubscribe<T>(Action<T> action)
    {
        if (!_subscribers.TryGetValue(typeof(T), out var subscribers)) return;

        subscribers = Delegate.Remove(subscribers, action);

        if (subscribers == null)
            _subscribers.Remove(typeof(T));
        else
            _subscribers[typeof(T)] = subscribers;
    }

    public void Publish<T>(T eventData)
    {
        if (_subscribers.TryGetValue(typeof(T), out var subscribers))
            ((Action<T>)subscribers)?.Invoke(eventData);
    }

    private sealed class Subscription : IDisposable
    {
        private Action _unsubscribe;
        public Subscription(Action unsubscribe) => _unsubscribe = unsubscribe;
        public void Dispose()
        {
            var unsubscribe = _unsubscribe;
            _unsubscribe = null;
            unsubscribe?.Invoke();
        }
    }
}
