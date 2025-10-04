using ECommerce.Shared.Events;

namespace ECommerce.Shared.EventStore
{
    public interface IEventStore
    {
        Task SaveEventsAsync(string aggregateId, IEnumerable<BaseEvent> events, int expectedVersion);
        Task<IEnumerable<BaseEvent>> GetEventsAsync(string aggregateId);
        Task<IEnumerable<BaseEvent>> GetEventsAsync(string aggregateId, int fromVersion);
        Task<IEnumerable<BaseEvent>> GetAllEventsAsync();
        Task<IEnumerable<BaseEvent>> GetEventsByTypeAsync(string eventType);
    }

    public interface IEventStoreRepository
    {
        Task AppendEventsAsync(string aggregateId, IEnumerable<EventData> events, int expectedVersion);
        Task<IEnumerable<EventData>> ReadEventsAsync(string aggregateId, int fromVersion = 0);
        Task<IEnumerable<EventData>> ReadAllEventsAsync();
    }

    public class EventData
    {
        public string AggregateId { get; set; } = string.Empty;
        public string EventType { get; set; } = string.Empty;
        public string Data { get; set; } = string.Empty;
        public string Metadata { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public int Version { get; set; }
        public Guid EventId { get; set; }
    }

    public class ConcurrencyException : Exception
    {
        public ConcurrencyException(string aggregateId, int expectedVersion, int actualVersion)
            : base($"Concurrency conflict for aggregate {aggregateId}. Expected version: {expectedVersion}, Actual version: {actualVersion}")
        {
            AggregateId = aggregateId;
            ExpectedVersion = expectedVersion;
            ActualVersion = actualVersion;
        }

        public string AggregateId { get; }
        public int ExpectedVersion { get; }
        public int ActualVersion { get; }
    }
}