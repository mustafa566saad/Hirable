using Hirable.Application;
using Hirable.Application.Common.Configuration;
using Hirable.Configuration;
using Hirable.EF;
using Hirable.EF.Seed;
using Hirable.Infrastructure;
using Hirable.Middleware;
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

// ── CORS Policy for Angular Frontend ──────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(
                "http://localhost:4200",
                "https://localhost:4200",
                "http://localhost:3000",
                "https://localhost:3000")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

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

// ── Seed Roles & Initial Data ──────────────────────────────────────────────────
await app.Services.SeedRolesAsync(app.Configuration);
await app.Services.SeedInitialDataAsync();
await app.Services.SeedV1TracksAsync();

// ── HTTP Pipeline ─────────────────────────────────────────────────────────────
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

app.MapControllers();

app.Run();
