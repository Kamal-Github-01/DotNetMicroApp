using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using InventoryService.Commands;
using InventoryService.Queries;
using InventoryService.Services;
using ECommerce.Shared.Messaging;
using Microsoft.Extensions.Logging;

namespace InventoryService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InventoryController : ControllerBase
    {
        private readonly IInventoryCommandService _commandService;
        private readonly IInventoryQueryService _queryService;
        private readonly IEventBus _eventBus;
        private readonly ILogger<InventoryController> _logger;

        public InventoryController(
            IInventoryCommandService commandService,
            IInventoryQueryService queryService,
            IEventBus eventBus,
            ILogger<InventoryController> logger)
        {
            _commandService = commandService;
            _queryService = queryService;
            _eventBus = eventBus;
            _logger = logger;
        }

        [HttpGet("{productId}")]
        public async Task<ActionResult<InventoryDto>> GetInventory(string productId)
        {
            try
            {
                var inventory = await _queryService.GetInventoryByProductIdAsync(productId);
                if (inventory == null)
                {
                    return NotFound($"Inventory for product {productId} not found");
                }

                return Ok(inventory);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving inventory for product {ProductId}", productId);
                return StatusCode(500, "An error occurred while retrieving inventory");
            }
        }

        [HttpGet("{productId}/availability")]
        public async Task<ActionResult<int>> GetAvailableStock(string productId)
        {
            try
            {
                var availableStock = await _queryService.GetAvailableStockAsync(productId);
                return Ok(new { productId, availableStock });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving available stock for product {ProductId}", productId);
                return StatusCode(500, "An error occurred while retrieving available stock");
            }
        }

        [HttpPost]
        [Authorize]
        public async Task<ActionResult> CreateInventory([FromBody] CreateInventoryCommand command)
        {
            try
            {
                await _commandService.CreateInventoryAsync(command);
                _logger.LogInformation("Inventory created for product {ProductId} with quantity {Quantity}", 
                    command.ProductId, command.InitialQuantity);
                
                return CreatedAtAction(nameof(GetInventory), new { productId = command.ProductId }, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating inventory for product {ProductId}", command.ProductId);
                return StatusCode(500, "An error occurred while creating inventory");
            }
        }

        [HttpPut("{productId}/adjust")]
        [Authorize]
        public async Task<ActionResult> AdjustStock([FromRoute] string productId, [FromBody] AdjustStockCommand command)
        {
            try
            {
                command.ProductId = productId;
                await _commandService.AdjustStockAsync(command);
                _logger.LogInformation("Stock adjusted for product {ProductId} by {Quantity} units", 
                    productId, command.Quantity);
                
                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adjusting stock for product {ProductId}", productId);
                return StatusCode(500, "An error occurred while adjusting stock");
            }
        }

        [HttpPost("{productId}/reserve")]
        [Authorize]
        public async Task<ActionResult> ReserveStock([FromRoute] string productId, [FromBody] ReserveStockCommand command)
        {
            try
            {
                command.ProductId = productId;
                await _commandService.ReserveStockAsync(command);
                _logger.LogInformation("Stock reserved for product {ProductId}, order {OrderId}, quantity {Quantity}", 
                    productId, command.OrderId, command.Quantity);
                
                return Ok(new { message = "Stock reserved successfully" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reserving stock for product {ProductId}, order {OrderId}", 
                    productId, command.OrderId);
                return StatusCode(500, "An error occurred while reserving stock");
            }
        }

        [HttpPost("{productId}/release")]
        [Authorize]
        public async Task<ActionResult> ReleaseReservation([FromRoute] string productId, [FromBody] ReleaseReservationCommand command)
        {
            try
            {
                command.ProductId = productId;
                await _commandService.ReleaseReservationAsync(command);
                _logger.LogInformation("Reservation released for product {ProductId}, order {OrderId}", 
                    productId, command.OrderId);
                
                return Ok(new { message = "Reservation released successfully" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error releasing reservation for product {ProductId}, order {OrderId}", 
                    productId, command.OrderId);
                return StatusCode(500, "An error occurred while releasing reservation");
            }
        }

        [HttpPost("{productId}/confirm")]
        [Authorize]
        public async Task<ActionResult> ConfirmReservation([FromRoute] string productId, [FromBody] ConfirmReservationCommand command)
        {
            try
            {
                command.ProductId = productId;
                await _commandService.ConfirmReservationAsync(command);
                _logger.LogInformation("Reservation confirmed for product {ProductId}, order {OrderId}", 
                    productId, command.OrderId);
                
                return Ok(new { message = "Reservation confirmed successfully" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error confirming reservation for product {ProductId}, order {OrderId}", 
                    productId, command.OrderId);
                return StatusCode(500, "An error occurred while confirming reservation");
            }
        }

        [HttpGet]
        [Authorize]
        public async Task<ActionResult<IEnumerable<InventoryDto>>> GetAllInventories(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var inventories = await _queryService.GetAllInventoriesAsync(page, pageSize);
                return Ok(inventories);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all inventories");
                return StatusCode(500, "An error occurred while retrieving inventories");
            }
        }

        [HttpGet("{productId}/reservations")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<StockReservationDto>>> GetReservations(string productId)
        {
            try
            {
                var reservations = await _queryService.GetReservationsAsync(productId);
                return Ok(reservations);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving reservations for product {ProductId}", productId);
                return StatusCode(500, "An error occurred while retrieving reservations");
            }
        }
    }
}