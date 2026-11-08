using System;

public interface IEventSubscriber
{
    IDisposable Subscribe<T>(Action<T> handler);
}
