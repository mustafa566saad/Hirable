using Hirable.Application;
using Hirable.EF;
using Hirable.Infrastructure;
using Hirable.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ── Service Registration ───────────────────────────────────────────────────────

// Layer: EF Core + ASP.NET Identity
builder.Services.AddEfServices(builder.Configuration);

// Layer: Application (MediatR + FluentValidation)
builder.Services.AddApplicationServices();

// Layer: Infrastructure (Redis, JWT Bearer, SES, RBAC policies)
builder.Services.AddInfrastructureServices(builder.Configuration, builder.Environment);

// ── API Services ──────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// ── Seed Roles ────────────────────────────────────────────────────────────────
await app.Services.SeedRolesAsync();

// ── HTTP Pipeline ─────────────────────────────────────────────────────────────

// Must be first so it catches exceptions from all subsequent middleware
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "OpenAPI V1");
    });
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
