using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductCatalogService.Models;
using ProductCatalogService.Services;
using ECommerce.Shared.Events;
using ECommerce.Shared.Messaging;

namespace ProductCatalogService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductController : ControllerBase
    {
        private readonly ProductCatalogContext _context;
        private readonly IEventBus _eventBus;
        private readonly ILogger<ProductController> _logger;

        public ProductController(
            ProductCatalogContext context, 
            IEventBus eventBus, 
            ILogger<ProductController> logger)
        {
            _context = context;
            _eventBus = eventBus;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Product>>> GetProducts(
            [FromQuery] string? categoryId = null,
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var query = _context.Products
                    .Include(p => p.Category)
                    .Where(p => p.IsActive)
                    .AsQueryable();

                if (!string.IsNullOrEmpty(categoryId))
                {
                    query = query.Where(p => p.CategoryId == categoryId);
                }

                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(p => p.Name.Contains(search) || p.Description.Contains(search));
                }

                var totalCount = await query.CountAsync();
                var products = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                Response.Headers.Add("X-Total-Count", totalCount.ToString());
                Response.Headers.Add("X-Page", page.ToString());
                Response.Headers.Add("X-Page-Size", pageSize.ToString());

                return Ok(products);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving products");
                return StatusCode(500, "An error occurred while retrieving products");
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Product>> GetProduct(string id)
        {
            try
            {
                var product = await _context.Products
                    .Include(p => p.Category)
                    .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

                if (product == null)
                {
                    return NotFound($"Product with ID {id} not found");
                }

                return Ok(product);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving product {ProductId}", id);
                return StatusCode(500, "An error occurred while retrieving the product");
            }
        }

        [HttpPost]
        [Authorize]
        public async Task<ActionResult<Product>> CreateProduct([FromBody] CreateProductRequest request)
        {
            try
            {
                // Verify category exists
                var categoryExists = await _context.Categories.AnyAsync(c => c.Id == request.CategoryId && c.IsActive);
                if (!categoryExists)
                {
                    return BadRequest($"Category with ID {request.CategoryId} not found");
                }

                var product = new Product
                {
                    Id = Guid.NewGuid().ToString(),
                    Name = request.Name,
                    Description = request.Description,
                    Price = request.Price,
                    CategoryId = request.CategoryId,
                    ImageUrl = request.ImageUrl,
                    StockQuantity = request.StockQuantity,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _context.Products.Add(product);
                await _context.SaveChangesAsync();

                // Publish ProductCreated event
                var productCreatedEvent = new ProductCreated(
                    product.Id,
                    product.Name,
                    product.Description,
                    product.Price,
                    product.CategoryId,
                    product.ImageUrl,
                    1
                );

                await _eventBus.PublishAsync(productCreatedEvent);

                _logger.LogInformation("Product created: {ProductId} - {ProductName}", product.Id, product.Name);

                return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating product");
                return StatusCode(500, "An error occurred while creating the product");
            }
        }

        [HttpPut("{id}")]
        [Authorize]
        public async Task<IActionResult> UpdateProduct(string id, [FromBody] UpdateProductRequest request)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);
                if (product == null)
                {
                    return NotFound($"Product with ID {id} not found");
                }

                var updated = false;

                if (request.Name != null && request.Name != product.Name)
                {
                    product.Name = request.Name;
                    updated = true;
                }

                if (request.Description != null && request.Description != product.Description)
                {
                    product.Description = request.Description;
                    updated = true;
                }

                if (request.Price.HasValue && request.Price != product.Price)
                {
                    product.Price = request.Price.Value;
                    updated = true;
                }

                if (request.CategoryId != null && request.CategoryId != product.CategoryId)
                {
                    var categoryExists = await _context.Categories.AnyAsync(c => c.Id == request.CategoryId && c.IsActive);
                    if (!categoryExists)
                    {
                        return BadRequest($"Category with ID {request.CategoryId} not found");
                    }
                    product.CategoryId = request.CategoryId;
                    updated = true;
                }

                if (request.ImageUrl != null && request.ImageUrl != product.ImageUrl)
                {
                    product.ImageUrl = request.ImageUrl;
                    updated = true;
                }

                if (request.StockQuantity.HasValue && request.StockQuantity != product.StockQuantity)
                {
                    product.StockQuantity = request.StockQuantity.Value;
                    updated = true;
                }

                if (request.IsActive.HasValue && request.IsActive != product.IsActive)
                {
                    product.IsActive = request.IsActive.Value;
                    updated = true;
                }

                if (updated)
                {
                    product.UpdatedAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Product updated: {ProductId} - {ProductName}", product.Id, product.Name);
                }

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating product {ProductId}", id);
                return StatusCode(500, "An error occurred while updating the product");
            }
        }

        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteProduct(string id)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);
                if (product == null)
                {
                    return NotFound($"Product with ID {id} not found");
                }

                // Soft delete
                product.IsActive = false;
                product.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Product deleted (soft): {ProductId} - {ProductName}", product.Id, product.Name);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting product {ProductId}", id);
                return StatusCode(500, "An error occurred while deleting the product");
            }
        }

        [HttpGet("categories")]
        public async Task<ActionResult<IEnumerable<Category>>> GetCategories()
        {
            try
            {
                var categories = await _context.Categories
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.Name)
                    .ToListAsync();

                return Ok(categories);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving categories");
                return StatusCode(500, "An error occurred while retrieving categories");
            }
        }

        [HttpGet("{id}/stock")]
        public async Task<ActionResult<int>> GetProductStock(string id)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);
                if (product == null)
                {
                    return NotFound($"Product with ID {id} not found");
                }

                return Ok(new { productId = id, stockQuantity = product.StockQuantity });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving stock for product {ProductId}", id);
                return StatusCode(500, "An error occurred while retrieving product stock");
            }
        }
    }
}