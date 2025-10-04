using System.ComponentModel.DataAnnotations;

namespace InventoryService.Commands
{
    public class CreateInventoryCommand
    {
        [Required]
        public string ProductId { get; set; } = string.Empty;

        [Required]
        [Range(0, int.MaxValue, ErrorMessage = "Initial quantity cannot be negative")]
        public int InitialQuantity { get; set; }
    }

    public class AdjustStockCommand
    {
        public string ProductId { get; set; } = string.Empty;

        [Required]
        [Range(int.MinValue, int.MaxValue, ErrorMessage = "Quantity adjustment is required")]
        public int Quantity { get; set; }

        [Required]
        [MaxLength(200)]
        public string Reason { get; set; } = string.Empty;
    }

    public class ReserveStockCommand
    {
        public string ProductId { get; set; } = string.Empty;

        [Required]
        public string OrderId { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be positive")]
        public int Quantity { get; set; }

        public int ReservationMinutes { get; set; } = 15;
    }

    public class ReleaseReservationCommand
    {
        public string ProductId { get; set; } = string.Empty;

        [Required]
        public string OrderId { get; set; } = string.Empty;
    }

    public class ConfirmReservationCommand
    {
        public string ProductId { get; set; } = string.Empty;

        [Required]
        public string OrderId { get; set; } = string.Empty;
    }
}