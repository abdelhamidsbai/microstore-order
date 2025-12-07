using Microsoft.EntityFrameworkCore;
using MicroStore.Order.Api.Clients;
using MicroStore.Order.Domain.Repositories;
using MicroStore.Order.Infrastructure.Data;
using MicroStore.Order.Infrastructure.Repositories;

// Ensure data directory exists BEFORE loading configuration
var dataDirectory = Path.Combine(AppContext.BaseDirectory, "data");
Directory.CreateDirectory(dataDirectory);

// Resolve the full path for SQLite database
var dbFilePath = Path.Combine(dataDirectory, "orders.db");

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add DbContext with resolved path
var connectionString = $"Data Source={dbFilePath}";
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseSqlite(connectionString));

// Add Repository
builder.Services.AddScoped<IOrderRepository, SqliteOrderRepository>();

// Add Database Seeder
builder.Services.AddScoped<IOrderDatabaseSeeder, OrderDatabaseSeeder>();

// Add HttpClient for ProductServiceClient
var productServiceUrl = builder.Configuration["ProductServiceUrl"];
builder.Services.AddHttpClient<ProductServiceClient>(client =>
{
    client.BaseAddress = new Uri(productServiceUrl ?? "http://localhost:8001");
});

builder.Services.AddControllers();

var app = builder.Build();

// Auto migrate database and seed data
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    dbContext.Database.EnsureCreated();

    // Seed initial data
    var seeder = scope.ServiceProvider.GetRequiredService<IOrderDatabaseSeeder>();
    seeder.Seed();
}


app.UseSwagger();
app.UseSwaggerUI();


app.MapControllers();

app.Run();

