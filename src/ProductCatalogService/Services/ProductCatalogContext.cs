using Microsoft.EntityFrameworkCore;
using ProductCatalogService.Models;

namespace ProductCatalogService.Services
{
    public class ProductCatalogContext : DbContext
    {
        public ProductCatalogContext(DbContextOptions<ProductCatalogContext> options) : base(options)
        {
        }

        public DbSet<Product> Products { get; set; } = null!;
        public DbSet<Category> Categories { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Product entity
            modelBuilder.Entity<Product>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Price).HasColumnType("decimal(18,2)");
                entity.HasOne(e => e.Category)
                      .WithMany(c => c.Products)
                      .HasForeignKey(e => e.CategoryId);
                
                entity.HasIndex(e => e.Name);
                entity.HasIndex(e => e.CategoryId);
                entity.HasIndex(e => e.IsActive);
            });

            // Configure Category entity
            modelBuilder.Entity<Category>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Name).IsUnique();
            });

            // Seed data
            SeedData(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            var categories = new[]
            {
                new Category { Id = "cat-electronics", Name = "Electronics", Description = "Electronic devices and accessories", CreatedAt = DateTime.UtcNow },
                new Category { Id = "cat-clothing", Name = "Clothing", Description = "Fashion and apparel", CreatedAt = DateTime.UtcNow },
                new Category { Id = "cat-books", Name = "Books", Description = "Books and literature", CreatedAt = DateTime.UtcNow },
                new Category { Id = "cat-home", Name = "Home & Garden", Description = "Home improvement and garden supplies", CreatedAt = DateTime.UtcNow }
            };

            modelBuilder.Entity<Category>().HasData(categories);

            var products = new[]
            {
                new Product 
                { 
                    Id = "prod-laptop-001", 
                    Name = "Gaming Laptop", 
                    Description = "High-performance gaming laptop with RTX 4060", 
                    Price = 1299.99m, 
                    CategoryId = "cat-electronics", 
                    ImageUrl = "/images/gaming-laptop.jpg", 
                    StockQuantity = 25,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Product 
                { 
                    Id = "prod-phone-001", 
                    Name = "Smartphone Pro", 
                    Description = "Latest smartphone with advanced camera system", 
                    Price = 899.99m, 
                    CategoryId = "cat-electronics", 
                    ImageUrl = "/images/smartphone-pro.jpg", 
                    StockQuantity = 50,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Product 
                { 
                    Id = "prod-tshirt-001", 
                    Name = "Cotton T-Shirt", 
                    Description = "Comfortable 100% cotton t-shirt", 
                    Price = 19.99m, 
                    CategoryId = "cat-clothing", 
                    ImageUrl = "/images/cotton-tshirt.jpg", 
                    StockQuantity = 100,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Product 
                { 
                    Id = "prod-jeans-001", 
                    Name = "Denim Jeans", 
                    Description = "Classic blue denim jeans", 
                    Price = 59.99m, 
                    CategoryId = "cat-clothing", 
                    ImageUrl = "/images/denim-jeans.jpg", 
                    StockQuantity = 75,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Product 
                { 
                    Id = "prod-book-001", 
                    Name = "Programming Guide", 
                    Description = "Complete guide to modern programming", 
                    Price = 39.99m, 
                    CategoryId = "cat-books", 
                    ImageUrl = "/images/programming-guide.jpg", 
                    StockQuantity = 30,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            };

            modelBuilder.Entity<Product>().HasData(products);
        }
    }
}