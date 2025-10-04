using ECommerce.Shared.Events;
using ECommerce.Shared.EventStore;

namespace InventoryService.Models
{
    public class InventoryAggregate
    {
        private readonly List<BaseEvent> _uncommittedEvents = new();
        
        public string Id { get; private set; } = string.Empty;
        public string ProductId { get; private set; } = string.Empty;
        public int AvailableQuantity { get; private set; }
        public int ReservedQuantity { get; private set; }
        public int TotalQuantity => AvailableQuantity + ReservedQuantity;
        public List<StockReservation> Reservations { get; private set; } = new();
        public int Version { get; private set; }
        public DateTime LastUpdated { get; private set; }

        // For event sourcing reconstruction
        public InventoryAggregate()
        {
        }

        // For new inventory creation
        public InventoryAggregate(string productId, int initialQuantity)
        {
            var @event = new InventoryCreated(
                Guid.NewGuid().ToString(),
                productId,
                initialQuantity,
                1
            );

            Apply(@event);
            MarkAsNew(@event);
        }

        public void AdjustStock(int quantity, string reason)
        {
            if (AvailableQuantity + quantity < 0)
                throw new InvalidOperationException("Cannot reduce stock below zero");

            var previousQuantity = AvailableQuantity;
            var @event = new StockUpdated(
                Id,
                ProductId,
                previousQuantity + quantity,
                previousQuantity,
                Version + 1
            );

            Apply(@event);
            MarkAsNew(@event);
        }

        public void ReserveStock(string orderId, int quantity)
        {
            if (quantity <= 0)
                throw new ArgumentException("Quantity must be positive");

            if (AvailableQuantity < quantity)
                throw new InvalidOperationException("Insufficient stock available for reservation");

            var reservation = new InventoryReservation
            {
                ProductId = ProductId,
                Quantity = quantity,
                ReservedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15)
            };

            var @event = new InventoryReserved(
                Id,
                orderId,
                new List<InventoryReservation> { reservation },
                Version + 1
            );

            Apply(@event);
            MarkAsNew(@event);
        }

        public void ReleaseReservation(string orderId)
        {
            var reservation = Reservations.FirstOrDefault(r => r.OrderId == orderId);
            if (reservation == null)
                throw new InvalidOperationException($"No reservation found for order {orderId}");

            var @event = new InventoryReleased(
                Id,
                orderId,
                new List<string> { ProductId },
                Version + 1
            );

            Apply(@event);
            MarkAsNew(@event);
        }

        public void ConfirmReservation(string orderId)
        {
            var reservation = Reservations.FirstOrDefault(r => r.OrderId == orderId);
            if (reservation == null)
                throw new InvalidOperationException($"No reservation found for order {orderId}");

            var @event = new InventoryReservationConfirmed(
                Id,
                orderId,
                reservation.Quantity,
                Version + 1
            );

            Apply(@event);
            MarkAsNew(@event);
        }

        // Event sourcing methods
        public void LoadFromHistory(IEnumerable<BaseEvent> events)
        {
            foreach (var @event in events)
            {
                Apply(@event, false);
            }
        }

        public IEnumerable<BaseEvent> GetUncommittedEvents()
        {
            return _uncommittedEvents.AsReadOnly();
        }

        public void MarkEventsAsCommitted()
        {
            _uncommittedEvents.Clear();
        }

        private void Apply(BaseEvent @event, bool isNew = true)
        {
            switch (@event)
            {
                case InventoryCreated inventoryCreated:
                    Apply(inventoryCreated);
                    break;
                case StockUpdated stockUpdated:
                    Apply(stockUpdated);
                    break;
                case InventoryReserved inventoryReserved:
                    Apply(inventoryReserved);
                    break;
                case InventoryReleased inventoryReleased:
                    Apply(inventoryReleased);
                    break;
                case InventoryReservationConfirmed reservationConfirmed:
                    Apply(reservationConfirmed);
                    break;
                default:
                    throw new InvalidOperationException($"Unhandled event type: {@event.GetType().Name}");
            }

            Version = @event.Version;
            LastUpdated = @event.Timestamp;

            if (isNew)
            {
                _uncommittedEvents.Add(@event);
            }
        }

        private void Apply(InventoryCreated @event)
        {
            Id = @event.AggregateId;
            ProductId = @event.ProductId;
            AvailableQuantity = @event.InitialQuantity;
            ReservedQuantity = 0;
        }

        private void Apply(StockUpdated @event)
        {
            AvailableQuantity = @event.NewQuantity;
        }

        private void Apply(InventoryReserved @event)
        {
            foreach (var reservation in @event.Reservations)
            {
                AvailableQuantity -= reservation.Quantity;
                ReservedQuantity += reservation.Quantity;
                
                Reservations.Add(new StockReservation
                {
                    OrderId = @event.OrderId,
                    ProductId = reservation.ProductId,
                    Quantity = reservation.Quantity,
                    ReservedAt = reservation.ReservedAt,
                    ExpiresAt = reservation.ExpiresAt
                });
            }
        }

        private void Apply(InventoryReleased @event)
        {
            var reservation = Reservations.FirstOrDefault(r => r.OrderId == @event.OrderId);
            if (reservation != null)
            {
                AvailableQuantity += reservation.Quantity;
                ReservedQuantity -= reservation.Quantity;
                Reservations.Remove(reservation);
            }
        }

        private void Apply(InventoryReservationConfirmed @event)
        {
            var reservation = Reservations.FirstOrDefault(r => r.OrderId == @event.OrderId);
            if (reservation != null)
            {
                ReservedQuantity -= @event.Quantity;
                Reservations.Remove(reservation);
                // Stock is now permanently removed from inventory
            }
        }

        private void MarkAsNew(BaseEvent @event)
        {
            _uncommittedEvents.Add(@event);
        }
    }

    // Additional event types specific to inventory
    public class InventoryCreated : BaseEvent
    {
        public string ProductId { get; set; }
        public int InitialQuantity { get; set; }

        public InventoryCreated(string inventoryId, string productId, int initialQuantity, int version)
            : base(nameof(InventoryCreated), inventoryId, version)
        {
            ProductId = productId;
            InitialQuantity = initialQuantity;
        }
    }

    public class InventoryReservationConfirmed : BaseEvent
    {
        public string OrderId { get; set; }
        public int Quantity { get; set; }

        public InventoryReservationConfirmed(string inventoryId, string orderId, int quantity, int version)
            : base(nameof(InventoryReservationConfirmed), inventoryId, version)
        {
            OrderId = orderId;
            Quantity = quantity;
        }
    }

    // Supporting models
    public class StockReservation
    {
        public string OrderId { get; set; } = string.Empty;
        public string ProductId { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public DateTime ReservedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
    }
}