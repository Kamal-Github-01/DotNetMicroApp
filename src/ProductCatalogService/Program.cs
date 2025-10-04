using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using ProductCatalogService.Services;
using ECommerce.Shared.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add CORS configuration
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactAppPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:3001")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Add Entity Framework with In-Memory database for development
builder.Services.AddDbContext<ProductCatalogContext>(options =>
    options.UseInMemoryDatabase("ProductCatalogDb"));

// Add JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes("SuperSecretKey123456789012345678901234567890"))
        };
    });

// Add Event Bus (Azure Service Bus)
builder.Services.AddSingleton<IEventBus, AzureServiceBusEventBus>();

// Add Health Checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ProductCatalogContext>();

// Set environment variable for service name (used in Service Bus subscriptions)
Environment.SetEnvironmentVariable("SERVICE_NAME", "product-catalog-service");

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Enable CORS
app.UseCors("ReactAppPolicy");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Add Health Check endpoint
app.MapHealthChecks("/health");

// Ensure database is created and seeded
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ProductCatalogContext>();
    context.Database.EnsureCreated();
}

// Configure structured logging
app.Logger.LogInformation("Product Catalog Service starting on port 5001");

app.Run();