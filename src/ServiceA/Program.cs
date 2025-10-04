var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient("ServiceB").AddHttpMessageHandler<ServiceA.Services.ClientCredentialsAuthHandler>();
builder.Services.AddTransient<ServiceA.Services.ClientCredentialsAuthHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add CORS configuration
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactAppPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Enable CORS
app.UseCors("ReactAppPolicy");

app.MapGet("/call-serviceb", async (IHttpClientFactory factory) =>
{
    var client = factory.CreateClient("ServiceB");
    var result = await client.GetStringAsync("http://serviceb:5002/api/order/secure-orders");
    return Results.Ok(result);
});

app.Run();
