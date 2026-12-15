using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using Inventory.Application.Interfaces;
using Inventory.Application.Services;
using Inventory.Infrastructure.Data;
using Inventory.Infrastructure.Messaging;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Repositories;
using Inventory.Worker;
using Shared.Messaging.BackgroundServices;
using Shared.Messaging.Configuration;
using Shared.Messaging.Interfaces;
using Shared.Messaging.RabbitMq;
using Shared.Messaging.Services;

// Environment and host configuration
Env.Load("../../../.env");

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddEnvironmentVariables();

// Database configuration
var connectionString = builder.Configuration["INVENTORYSERVICEDB:CONNECTIONSTRING"]
    ?? throw new InvalidOperationException(
        "Inventory Service Database connection string is missing in configuration.");

// Database
builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseNpgsql(connectionString));

// Application services
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IInventoryInboxService, InventoryInboxService>();

// Shared Messaging Services
builder.Services.AddScoped<IInboxService, InboxService>();

// Infrastructure services
builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();
builder.Services.AddScoped<IInboxRepository, InboxRepository>();
builder.Services.AddScoped<IUnitOfWork, InventoryUnitOfWork>();
builder.Services.AddScoped<IEventHandler, InventoryEventHandler>();

// RabbitMQ configuration
builder.Services
    .AddOptions<RabbitMqSettings>()
    .Bind(builder.Configuration.GetSection("RabbitMQ"))
    .Validate(settings =>
        !string.IsNullOrEmpty(settings.Host)
        && !string.IsNullOrEmpty(settings.Username)
        && !string.IsNullOrEmpty(settings.Password),
        "RabbitMQ configuration is invalid.")
    .ValidateOnStart();

// RabbitMQ services
builder.Services.AddSingleton<IRabbitMqConnection, RabbitMqConnection>();
builder.Services.AddSingleton<InventoryServiceTopology>();
builder.Services.AddSingleton<IEventConsumer, EventConsumer>();
builder.Services.AddScoped<IEventPublisher, EventPublisher>();

// Background services
builder.Services.AddHostedService<InboxBackgroundService>();
builder.Services.AddHostedService<InventoryEventWorker>();

// Build application
var host = builder.Build();

// Initialize RabbitMQ topology
await using (var scope = host.Services.CreateAsyncScope())
{
    var topology = scope.ServiceProvider
        .GetRequiredService<InventoryServiceTopology>();

    await topology.ConfigureAsync(CancellationToken.None);
}

// Run application
await host.RunAsync();