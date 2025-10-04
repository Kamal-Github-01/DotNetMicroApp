using ECommerce.Shared.Events;

namespace ECommerce.Shared.Messaging
{
    public interface IEventBus
    {
        Task PublishAsync<T>(T @event) where T : BaseEvent;
        Task SubscribeAsync<T>(Func<T, Task> handler) where T : BaseEvent;
    }

    public interface IEventHandler<in T> where T : BaseEvent
    {
        Task HandleAsync(T @event);
    }
}