using Hirable.Application;
using Hirable.Application.Common.Configuration;
using Hirable.Configuration;
using Hirable.EF;
using Hirable.EF.Seed;
using Hirable.Infrastructure;
using Hirable.Middleware;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

EnvFileLoader.Load();

var builder = WebApplication.CreateBuilder(args);

// ── Service Registration ───────────────────────────────────────────────────────

// Layer: EF Core + ASP.NET Identity
builder.Services.AddEfServices(builder.Configuration);

// Layer: Application (MediatR + FluentValidation)
builder.Services.AddApplicationServices();

// Layer: Infrastructure (Redis, JWT Bearer, SES, RBAC policies)
builder.Services.AddInfrastructureServices(builder.Configuration, builder.Environment);

// ── CORS Policy for Frontend ──────────────────────────────────────────────────
var configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
var allowedOrigins = configuredOrigins is { Length: > 0 }
    ? configuredOrigins
    : new[]
    {
        "http://localhost:4200",
        "https://localhost:4200",
        "http://localhost:3000",
        "https://localhost:3000"
    };

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// ── Reverse Proxy Forwarded Headers & Health Checks ──────────────────────────
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});
builder.Services.AddHealthChecks();

// ── API Services ──────────────────────────────────────────────────────────────
builder.Services.Configure<FeatureFlagsOptions>(
    builder.Configuration.GetSection(FeatureFlagsOptions.SectionName));
builder.Services.Configure<ExamSettingsOptions>(
    builder.Configuration.GetSection(ExamSettingsOptions.SectionName));
builder.Services.Configure<MockInterviewSettingsOptions>(
    builder.Configuration.GetSection(MockInterviewSettingsOptions.SectionName));
builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth-preauth", httpContext =>
    {
        var ipKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ipKey,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            });
    });
});

var app = builder.Build();

// ── Apply Pending Migrations & Seed Roles / Initial Data ──────────────────────
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (dbContext.Database.IsRelational())
    {
        await dbContext.Database.MigrateAsync();
    }
}

await app.Services.SeedRolesAsync(app.Configuration);
await app.Services.SeedInitialDataAsync();
await app.Services.SeedV1TracksAsync();

// ── HTTP Pipeline ─────────────────────────────────────────────────────────────
app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Hirable OpenAPI V1");
        options.RoutePrefix = "swagger";
    });
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();
