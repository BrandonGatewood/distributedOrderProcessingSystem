
using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using OrderService.Api.Workers;
using OrderService.Application.Interfaces;
using OrderService.Application.Services;
using OrderService.Infrastructure.Data;
using OrderService.Infrastructure.Messaging;
using OrderService.Infrastructure.Messaging.Topology;
using OrderService.Infrastructure.Repositories;
using Shared.Messaging.BackgroundServices;
using Shared.Messaging.Configuration;
using Shared.Messaging.Interfaces;
using Shared.Messaging.RabbitMq;
using Shared.Messaging.Services;

Env.Load("../../../.env");

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddEnvironmentVariables();

// Db Configuration
var connectionString = builder.Configuration["ORDERSERVICEDB:CONNECTIONSTRING"]
    ?? throw new InvalidOperationException("Order Service Database connection string is missing in configuration.");

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderApplicationService, OrderApplicationService>();
builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();
builder.Services.AddScoped<IOutboxService, OutboxService>();

// Messaging
builder.Services.AddScoped<IEventDispatcher, OrderEventDispatcher>();
builder.Services.AddScoped<IEventPublisher, EventPublisher>();
builder.Services.AddScoped<IEventConsumer, EventConsumer>();

// RabbitMQ
builder.Services.AddSingleton<IRabbitMqConnection, RabbitMqConnection>();
builder.Services.AddSingleton<OrderRabbitMqTopology>();

// Background Services
builder.Services.AddHostedService<OutboxBackgroundService>();
builder.Services.AddHostedService<OrderEventWorker>();

builder.Services.AddDbContext<OrderDbContext>(options =>
{
    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.EnableRetryOnFailure(3);
    });
});

builder.Services
    .AddOptions<RabbitMqSettings>()
    .Bind(builder.Configuration.GetSection("RabbitMQ"))
    .Validate(settings =>
    {
        return !string.IsNullOrEmpty(settings.Host)
            && !string.IsNullOrEmpty(settings.Username)
            && !string.IsNullOrEmpty(settings.Password);
    }, "RabbitMQ configuration is invalid.")
    .ValidateOnStart();

var app = builder.Build();

// Configure RabbitMQ topology before starting hosted services
var topology = app.Services.GetRequiredService<OrderRabbitMqTopology>();

await topology.ConfigureAsync(CancellationToken.None);

app.MapControllers();

app.Run();
