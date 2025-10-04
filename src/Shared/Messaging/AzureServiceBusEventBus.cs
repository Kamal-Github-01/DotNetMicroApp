using Azure.Messaging.ServiceBus;
using ECommerce.Shared.Events;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;

namespace ECommerce.Shared.Messaging
{
    public class AzureServiceBusEventBus : IEventBus, IDisposable
    {
        private readonly ServiceBusClient _client;
        private readonly ILogger<AzureServiceBusEventBus> _logger;
        private readonly Dictionary<Type, string> _topicMappings;
        private readonly Dictionary<Type, ServiceBusProcessor> _processors;

        public AzureServiceBusEventBus(IConfiguration configuration, ILogger<AzureServiceBusEventBus> logger)
        {
            var connectionString = configuration.GetConnectionString("ServiceBus");
            _client = new ServiceBusClient(connectionString);
            _logger = logger;
            _processors = new Dictionary<Type, ServiceBusProcessor>();

            // Map events to topics
            _topicMappings = new Dictionary<Type, string>
            {
                { typeof(OrderCreated), "order-events" },
                { typeof(OrderUpdated), "order-events" },
                { typeof(OrderCancelled), "order-events" },
                { typeof(InventoryReserved), "inventory-events" },
                { typeof(InventoryReleased), "inventory-events" },
                { typeof(StockUpdated), "inventory-events" },
                { typeof(PaymentInitiated), "payment-events" },
                { typeof(PaymentCompleted), "payment-events" },
                { typeof(PaymentFailed), "payment-events" },
                { typeof(NotificationSent), "notification-events" },
                { typeof(ProductCreated), "product-events" }
            };
        }

        public async Task PublishAsync<T>(T @event) where T : BaseEvent
        {
            try
            {
                if (!_topicMappings.TryGetValue(typeof(T), out var topicName))
                {
                    _logger.LogWarning("No topic mapping found for event type {EventType}", typeof(T).Name);
                    return;
                }

                var sender = _client.CreateSender(topicName);
                var messageBody = JsonSerializer.Serialize(@event);
                var message = new ServiceBusMessage(Encoding.UTF8.GetBytes(messageBody))
                {
                    Subject = typeof(T).Name,
                    MessageId = @event.EventId.ToString(),
                    CorrelationId = @event.AggregateId,
                    ApplicationProperties =
                    {
                        { "EventType", typeof(T).Name },
                        { "AggregateId", @event.AggregateId },
                        { "Version", @event.Version },
                        { "Timestamp", @event.Timestamp.ToString("O") }
                    }
                };

                await sender.SendMessageAsync(message);
                _logger.LogInformation("Published event {EventType} for aggregate {AggregateId}", 
                    typeof(T).Name, @event.AggregateId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to publish event {EventType} for aggregate {AggregateId}", 
                    typeof(T).Name, @event.AggregateId);
                throw;
            }
        }

        public async Task SubscribeAsync<T>(Func<T, Task> handler) where T : BaseEvent
        {
            try
            {
                if (!_topicMappings.TryGetValue(typeof(T), out var topicName))
                {
                    _logger.LogWarning("No topic mapping found for event type {EventType}", typeof(T).Name);
                    return;
                }

                // Use the service name and event type to create a unique subscription name
                var subscriptionName = $"{Environment.GetEnvironmentVariable("SERVICE_NAME") ?? "unknown"}-{typeof(T).Name.ToLower()}";
                var processor = _client.CreateProcessor(topicName, subscriptionName, new ServiceBusProcessorOptions
                {
                    AutoCompleteMessages = false,
                    MaxConcurrentCalls = 1
                });

                processor.ProcessMessageAsync += async args =>
                {
                    try
                    {
                        var messageBody = Encoding.UTF8.GetString(args.Message.Body);
                        var @event = JsonSerializer.Deserialize<T>(messageBody);
                        
                        if (@event != null)
                        {
                            await handler(@event);
                            await args.CompleteMessageAsync(args.Message);
                            _logger.LogInformation("Processed event {EventType} for aggregate {AggregateId}", 
                                typeof(T).Name, @event.AggregateId);
                        }
                        else
                        {
                            _logger.LogWarning("Failed to deserialize message for event type {EventType}", typeof(T).Name);
                            await args.AbandonMessageAsync(args.Message);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing event {EventType}", typeof(T).Name);
                        await args.AbandonMessageAsync(args.Message);
                    }
                };

                processor.ProcessErrorAsync += args =>
                {
                    _logger.LogError(args.Exception, "Error in Service Bus processor for {EventType}", typeof(T).Name);
                    return Task.CompletedTask;
                };

                _processors[typeof(T)] = processor;
                await processor.StartProcessingAsync();

                _logger.LogInformation("Started processing events of type {EventType} from topic {TopicName}", 
                    typeof(T).Name, topicName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to subscribe to events of type {EventType}", typeof(T).Name);
                throw;
            }
        }

        public void Dispose()
        {
            foreach (var processor in _processors.Values)
            {
                processor?.StopProcessingAsync().GetAwaiter().GetResult();
                processor?.DisposeAsync().GetAwaiter().GetResult();
            }

            _client?.DisposeAsync().GetAwaiter().GetResult();
        }
    }
}