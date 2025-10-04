using ECommerce.Shared.Events;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using System.Data;

namespace ECommerce.Shared.EventStore
{
    public class SqlEventStore : IEventStore
    {
        private readonly IEventStoreRepository _repository;
        private readonly ILogger<SqlEventStore> _logger;

        public SqlEventStore(IEventStoreRepository repository, ILogger<SqlEventStore> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        public async Task SaveEventsAsync(string aggregateId, IEnumerable<BaseEvent> events, int expectedVersion)
        {
            var eventDataList = events.Select(e => new EventData
            {
                AggregateId = aggregateId,
                EventType = e.EventType,
                Data = JsonSerializer.Serialize(e),
                Metadata = JsonSerializer.Serialize(new { CorrelationId = Guid.NewGuid() }),
                Timestamp = e.Timestamp,
                Version = e.Version,
                EventId = e.EventId
            });

            await _repository.AppendEventsAsync(aggregateId, eventDataList, expectedVersion);
            _logger.LogInformation("Saved {EventCount} events for aggregate {AggregateId}", events.Count(), aggregateId);
        }

        public async Task<IEnumerable<BaseEvent>> GetEventsAsync(string aggregateId)
        {
            return await GetEventsAsync(aggregateId, 0);
        }

        public async Task<IEnumerable<BaseEvent>> GetEventsAsync(string aggregateId, int fromVersion)
        {
            var eventData = await _repository.ReadEventsAsync(aggregateId, fromVersion);
            var events = eventData.Select(DeserializeEvent).Where(e => e != null);
            _logger.LogInformation("Retrieved {EventCount} events for aggregate {AggregateId} from version {FromVersion}", 
                events.Count(), aggregateId, fromVersion);
            return events!;
        }

        public async Task<IEnumerable<BaseEvent>> GetAllEventsAsync()
        {
            var eventData = await _repository.ReadAllEventsAsync();
            var events = eventData.Select(DeserializeEvent).Where(e => e != null);
            return events!;
        }

        public async Task<IEnumerable<BaseEvent>> GetEventsByTypeAsync(string eventType)
        {
            var allEvents = await GetAllEventsAsync();
            return allEvents.Where(e => e.EventType == eventType);
        }

        private BaseEvent? DeserializeEvent(EventData eventData)
        {
            try
            {
                var eventType = Type.GetType($"ECommerce.Shared.Events.{eventData.EventType}");
                if (eventType == null)
                {
                    _logger.LogWarning("Unknown event type: {EventType}", eventData.EventType);
                    return null;
                }

                var @event = JsonSerializer.Deserialize(eventData.Data, eventType) as BaseEvent;
                return @event;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to deserialize event {EventId} of type {EventType}", 
                    eventData.EventId, eventData.EventType);
                return null;
            }
        }
    }

    public class SqlEventStoreRepository : IEventStoreRepository
    {
        private readonly string _connectionString;
        private readonly ILogger<SqlEventStoreRepository> _logger;

        public SqlEventStoreRepository(string connectionString, ILogger<SqlEventStoreRepository> logger)
        {
            _connectionString = connectionString;
            _logger = logger;
        }

        public async Task AppendEventsAsync(string aggregateId, IEnumerable<EventData> events, int expectedVersion)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            using var transaction = connection.BeginTransaction();
            try
            {
                // Check current version
                var currentVersion = await GetCurrentVersionAsync(connection, transaction, aggregateId);
                if (currentVersion != expectedVersion)
                {
                    throw new ConcurrencyException(aggregateId, expectedVersion, currentVersion);
                }

                // Insert events
                foreach (var eventData in events)
                {
                    await InsertEventAsync(connection, transaction, eventData);
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<IEnumerable<EventData>> ReadEventsAsync(string aggregateId, int fromVersion = 0)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = @"
                SELECT EventId, AggregateId, EventType, Data, Metadata, Timestamp, Version
                FROM EventStore 
                WHERE AggregateId = @AggregateId AND Version > @FromVersion
                ORDER BY Version";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@AggregateId", aggregateId);
            command.Parameters.AddWithValue("@FromVersion", fromVersion);

            var events = new List<EventData>();
            using var reader = await command.ExecuteReaderAsync();
            
            while (await reader.ReadAsync())
            {
                events.Add(new EventData
                {
                    EventId = reader.GetGuid("EventId"),
                    AggregateId = reader.GetString("AggregateId"),
                    EventType = reader.GetString("EventType"),
                    Data = reader.GetString("Data"),
                    Metadata = reader.GetString("Metadata"),
                    Timestamp = reader.GetDateTime("Timestamp"),
                    Version = reader.GetInt32("Version")
                });
            }

            return events;
        }

        public async Task<IEnumerable<EventData>> ReadAllEventsAsync()
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = @"
                SELECT EventId, AggregateId, EventType, Data, Metadata, Timestamp, Version
                FROM EventStore 
                ORDER BY Timestamp, Version";

            using var command = new SqlCommand(sql, connection);

            var events = new List<EventData>();
            using var reader = await command.ExecuteReaderAsync();
            
            while (await reader.ReadAsync())
            {
                events.Add(new EventData
                {
                    EventId = reader.GetGuid("EventId"),
                    AggregateId = reader.GetString("AggregateId"),
                    EventType = reader.GetString("EventType"),
                    Data = reader.GetString("Data"),
                    Metadata = reader.GetString("Metadata"),
                    Timestamp = reader.GetDateTime("Timestamp"),
                    Version = reader.GetInt32("Version")
                });
            }

            return events;
        }

        private async Task<int> GetCurrentVersionAsync(SqlConnection connection, SqlTransaction transaction, string aggregateId)
        {
            const string sql = "SELECT ISNULL(MAX(Version), 0) FROM EventStore WHERE AggregateId = @AggregateId";
            
            using var command = new SqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("@AggregateId", aggregateId);
            
            var result = await command.ExecuteScalarAsync();
            return (int)(result ?? 0);
        }

        private async Task InsertEventAsync(SqlConnection connection, SqlTransaction transaction, EventData eventData)
        {
            const string sql = @"
                INSERT INTO EventStore (EventId, AggregateId, EventType, Data, Metadata, Timestamp, Version)
                VALUES (@EventId, @AggregateId, @EventType, @Data, @Metadata, @Timestamp, @Version)";

            using var command = new SqlCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("@EventId", eventData.EventId);
            command.Parameters.AddWithValue("@AggregateId", eventData.AggregateId);
            command.Parameters.AddWithValue("@EventType", eventData.EventType);
            command.Parameters.AddWithValue("@Data", eventData.Data);
            command.Parameters.AddWithValue("@Metadata", eventData.Metadata);
            command.Parameters.AddWithValue("@Timestamp", eventData.Timestamp);
            command.Parameters.AddWithValue("@Version", eventData.Version);

            await command.ExecuteNonQueryAsync();
        }
    }
}