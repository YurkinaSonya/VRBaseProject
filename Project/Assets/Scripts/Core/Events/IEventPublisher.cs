public interface IEventPublisher
{
    void Publish<T>(T eventData);
}
