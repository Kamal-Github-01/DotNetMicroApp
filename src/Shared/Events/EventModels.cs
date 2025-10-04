using System;

namespace ECommerce.Shared.Events
{
    // Base event class
    public abstract class BaseEvent
    {
        public Guid EventId { get; set; } = Guid.NewGuid();
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string EventType { get; set; }
        public string AggregateId { get; set; }
        public int Version { get; set; }
        
        protected BaseEvent(string eventType, string aggregateId, int version)
        {
            EventType = eventType;
            AggregateId = aggregateId;
            Version = version;
        }
    }

    // Order Events
    public class OrderCreated : BaseEvent
    {
        public string CustomerId { get; set; }
        public List<OrderItem> Items { get; set; }
        public decimal TotalAmount { get; set; }
        public string ShippingAddress { get; set; }
        public DateTime OrderDate { get; set; }

        public OrderCreated(string orderId, string customerId, List<OrderItem> items, 
            decimal totalAmount, string shippingAddress, int version = 1) 
            : base(nameof(OrderCreated), orderId, version)
        {
            CustomerId = customerId;
            Items = items;
            TotalAmount = totalAmount;
            ShippingAddress = shippingAddress;
            OrderDate = DateTime.UtcNow;
        }
    }

    public class OrderUpdated : BaseEvent
    {
        public string Status { get; set; }
        public string Reason { get; set; }

        public OrderUpdated(string orderId, string status, string reason, int version) 
            : base(nameof(OrderUpdated), orderId, version)
        {
            Status = status;
            Reason = reason;
        }
    }

    public class OrderCancelled : BaseEvent
    {
        public string Reason { get; set; }
        public DateTime CancelledDate { get; set; }

        public OrderCancelled(string orderId, string reason, int version) 
            : base(nameof(OrderCancelled), orderId, version)
        {
            Reason = reason;
            CancelledDate = DateTime.UtcNow;
        }
    }

    // Inventory Events
    public class InventoryReserved : BaseEvent
    {
        public string OrderId { get; set; }
        public List<InventoryReservation> Reservations { get; set; }

        public InventoryReserved(string inventoryId, string orderId, 
            List<InventoryReservation> reservations, int version) 
            : base(nameof(InventoryReserved), inventoryId, version)
        {
            OrderId = orderId;
            Reservations = reservations;
        }
    }

    public class InventoryReleased : BaseEvent
    {
        public string OrderId { get; set; }
        public List<string> ProductIds { get; set; }

        public InventoryReleased(string inventoryId, string orderId, 
            List<string> productIds, int version) 
            : base(nameof(InventoryReleased), inventoryId, version)
        {
            OrderId = orderId;
            ProductIds = productIds;
        }
    }

    public class StockUpdated : BaseEvent
    {
        public string ProductId { get; set; }
        public int NewQuantity { get; set; }
        public int PreviousQuantity { get; set; }

        public StockUpdated(string inventoryId, string productId, 
            int newQuantity, int previousQuantity, int version) 
            : base(nameof(StockUpdated), inventoryId, version)
        {
            ProductId = productId;
            NewQuantity = newQuantity;
            PreviousQuantity = previousQuantity;
        }
    }

    // Payment Events
    public class PaymentInitiated : BaseEvent
    {
        public string OrderId { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }

        public PaymentInitiated(string paymentId, string orderId, 
            decimal amount, string paymentMethod, int version) 
            : base(nameof(PaymentInitiated), paymentId, version)
        {
            OrderId = orderId;
            Amount = amount;
            PaymentMethod = paymentMethod;
        }
    }

    public class PaymentCompleted : BaseEvent
    {
        public string OrderId { get; set; }
        public decimal Amount { get; set; }
        public string TransactionId { get; set; }
        public DateTime CompletedDate { get; set; }

        public PaymentCompleted(string paymentId, string orderId, 
            decimal amount, string transactionId, int version) 
            : base(nameof(PaymentCompleted), paymentId, version)
        {
            OrderId = orderId;
            Amount = amount;
            TransactionId = transactionId;
            CompletedDate = DateTime.UtcNow;
        }
    }

    public class PaymentFailed : BaseEvent
    {
        public string OrderId { get; set; }
        public string Reason { get; set; }
        public string ErrorCode { get; set; }

        public PaymentFailed(string paymentId, string orderId, 
            string reason, string errorCode, int version) 
            : base(nameof(PaymentFailed), paymentId, version)
        {
            OrderId = orderId;
            Reason = reason;
            ErrorCode = errorCode;
        }
    }

    // Notification Events
    public class NotificationSent : BaseEvent
    {
        public string RecipientId { get; set; }
        public string NotificationType { get; set; }
        public string Channel { get; set; } // Email, SMS, Push
        public string Subject { get; set; }
        public string Message { get; set; }

        public NotificationSent(string notificationId, string recipientId, 
            string notificationType, string channel, string subject, string message, int version) 
            : base(nameof(NotificationSent), notificationId, version)
        {
            RecipientId = recipientId;
            NotificationType = notificationType;
            Channel = channel;
            Subject = subject;
            Message = message;
        }
    }

    // Product Events
    public class ProductCreated : BaseEvent
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public string CategoryId { get; set; }
        public string ImageUrl { get; set; }

        public ProductCreated(string productId, string name, string description, 
            decimal price, string categoryId, string imageUrl, int version) 
            : base(nameof(ProductCreated), productId, version)
        {
            Name = name;
            Description = description;
            Price = price;
            CategoryId = categoryId;
            ImageUrl = imageUrl;
        }
    }

    // Supporting Models
    public class OrderItem
    {
        public string ProductId { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice => Quantity * UnitPrice;
    }

    public class InventoryReservation
    {
        public string ProductId { get; set; }
        public int Quantity { get; set; }
        public DateTime ReservedAt { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddMinutes(15);
    }
}