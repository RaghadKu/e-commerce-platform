using Asp.Versioning.ApiExplorer;
using ECommerce.Host.Configuration;
using ECommerce.Host.Middlewares;
using ECommerce.Host.Seeders;
using ECommerce.Inventory.Contracts;
using ECommerce.Modules.Notifications;
using ECommerce.Modules.Orders;
using ECommerce.Modules.Products;
using ECommerce.Modules.Users;
using ECommerce.SharedKernel;
using ECommerce.SharedKernel.Messaging;
using ECommerce.SharedKernel.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi.Models;
using Prometheus;
using Serilog;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "ECommerce.Host")
    .Enrich.WithProperty("Environment", Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production")
    .WriteTo.Console(new CompactJsonFormatter())
    .CreateLogger();

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog();

if (builder.Configuration.GetValue<bool>(
        "Monitoring:UsePrivateMetricsPort"))
{
    builder.WebHost.ConfigureKestrel(options =>
    {
        options.ListenAnyIP(8080);
        options.ListenAnyIP(9100);
    });
}

// Controllers
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Shared Kernel
builder.Services.AddSharedKernel(builder.Configuration);
builder.Services.AddReadConsistency();
builder.Services.AddMessaging(builder.Configuration);

// Modules
builder.Services.AddUsersModule(builder.Configuration);
builder.Services.AddProductsModule(builder.Configuration);
builder.Services.AddOrdersModule(builder.Configuration);
builder.Services.AddNotificationsModule(builder.Configuration);
builder.Services.AddInventoryContracts();

// Authentication
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer();

// Authorization
builder.Services.AddAuthorization();

// Health Checks
builder.Services.AddHealthChecks();

// Swagger
builder.Services.ConfigureOptions<ConfigureSwaggerOptions>();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the access token only."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Seeder
builder.Services.AddScoped<DevelopmentDataSeeder>();

WebApplication app = builder.Build();

// Use Correlation ID Middleware
app.UseMiddleware<CorrelationIdMiddleware>();

// Serilog Request Logging
app.UseSerilogRequestLogging();

// Database Seeding
if (builder.Configuration.GetValue<bool>("seed-catalog"))
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Database seeding is only allowed in Development.");
    }

    await using var scope = app.Services.CreateAsyncScope();

    var seeder = scope.ServiceProvider
        .GetRequiredService<DevelopmentDataSeeder>();

    await seeder.SeedAsync(CancellationToken.None);

    return;
}

// Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        var provider = app.Services
            .GetRequiredService<IApiVersionDescriptionProvider>();

        foreach (var description in provider.ApiVersionDescriptions)
        {
            options.SwaggerEndpoint(
                $"/swagger/{description.GroupName}/swagger.json",
                description.GroupName.ToUpperInvariant());
        }
    });
}

// Routing must run before HTTP metrics.
app.UseRouting();

// Prometheus HTTP Metrics
app.UseHttpMetrics(options =>
{
    options.AddCustomLabel("api_version", context =>
        context.Request.RouteValues.TryGetValue(
            "version", out var version)
                ? version?.ToString() ?? "unversioned"
                : "unversioned");
});

// Exception Handling
app.UseExceptionHandler();
app.UseStatusCodePages();

// Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// Custom Middleware
app.UseMiddleware<RequestTimingMiddleware>();
app.UseMiddleware<ConsistencyMiddleware>();

// Endpoints
app.MapControllers();
app.MapNotificationsHubs();
app.MapHealthChecks("/health");

// Prometheus Metrics Endpoint
app.MapMetrics("/metrics");

await app.RunAsync();

public partial class Program;
