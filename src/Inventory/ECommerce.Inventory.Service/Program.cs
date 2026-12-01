using ECommerce.Inventory.Service.Api;
using ECommerce.Inventory.Service.Application;
using ECommerce.Inventory.Service.Infrastructure;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using Prometheus;
using Serilog;
using Serilog.Formatting.Compact;
using ECommerce.Inventory.Service.Application.Middlewares;

Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "ECommerce.Inventory")
    .Enrich.WithProperty("Environment", Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production")
    .WriteTo.Console(new CompactJsonFormatter())
    .CreateLogger();

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog();

// Configure application and private metrics ports.
if (builder.Configuration.GetValue<bool>(
        "Monitoring:UsePrivateMetricsPort"))
{
    builder.WebHost.ConfigureKestrel(options =>
    {
        // gRPC endpoint: HTTP/2 only
        options.ListenAnyIP(8080, listen =>
        {
            listen.Protocols = HttpProtocols.Http2;
        });

        // Prometheus metrics endpoint: HTTP/1.1
        options.ListenAnyIP(9100, listen =>
        {
            listen.Protocols = HttpProtocols.Http1;
        });
    });
}

builder.Services.AddGrpc();
builder.Services.AddGrpcReflection();

builder.Services.AddDbContext<InventoryDbContext>((sp, options) =>
{
    var connectionString = sp.GetRequiredService<IConfiguration>()
        .GetConnectionString("InventoryDb")
        ?? throw new InvalidOperationException(
            "Connection string 'InventoryDb' is not configured.");

    options.UseSqlServer(connectionString);
});

builder.Services.AddScoped<StockManager>();
builder.Services.AddHostedService<InventoryDbInitializer>();

WebApplication app = builder.Build();

// Use Correlation ID Middleware
app.UseMiddleware<CorrelationIdMiddleware>();

// Serilog Request Logging
app.UseSerilogRequestLogging();

// Prometheus HTTP Metrics
app.UseRouting();
app.UseHttpMetrics();

app.MapGrpcService<InventoryGrpcService>();

if (app.Environment.IsDevelopment())
{
    app.MapGrpcReflectionService();
}

app.MapMetrics("/metrics");

await app.RunAsync();

public partial class Program;
