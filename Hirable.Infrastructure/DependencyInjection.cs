using Amazon;
using Amazon.SimpleEmail;
using Hirable.Application.Common.Interfaces;
using Hirable.Infrastructure.AI;
using Hirable.Infrastructure.Auth;
using Hirable.Infrastructure.Cache;
using Hirable.Infrastructure.Email;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;
using System.Text;

namespace Hirable.Infrastructure;

/// <summary>
/// Registers all Infrastructure-layer services into the DI container.
/// Call from Program.cs: <c>builder.Services.AddInfrastructureServices(builder.Configuration, builder.Environment);</c>
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        // ── Options binding ───────────────────────────────────────────────────
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SesOptions>(configuration.GetSection(SesOptions.SectionName));
        services.Configure<GoogleAuthOptions>(configuration.GetSection(GoogleAuthOptions.SectionName));
        services.Configure<GeminiOptions>(configuration.GetSection(GeminiOptions.SectionName));

        // ── Redis ─────────────────────────────────────────────────────────────
        var redisConnectionString = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("Redis connection string 'Redis' is not configured.");

        services.AddSingleton<IConnectionMultiplexer>(
            ConnectionMultiplexer.Connect(redisConnectionString));

        services.AddScoped<ICacheService, RedisCacheService>();

        // ── Auth services ─────────────────────────────────────────────────────
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddSingleton<IGoogleAuthService, GoogleAuthService>();
        services.AddSingleton<IAiInterviewService, GeminiAiInterviewService>();

        // ── Email ─────────────────────────────────────────────────────────────
        if (environment.IsDevelopment())
        {
            services.AddScoped<IEmailService, DevEmailService>();
        }
        else
        {
            // Register SES client as Singleton — reuses the underlying HTTP connection pool
            var sesOpts = configuration.GetSection(SesOptions.SectionName).Get<SesOptions>() ?? new SesOptions();
            services.AddSingleton<IAmazonSimpleEmailService>(
                new AmazonSimpleEmailServiceClient(RegionEndpoint.GetBySystemName(sesOpts.Region)));
            services.AddScoped<IEmailService, SesEmailService>();
        }

        // ── JWT Bearer Authentication ─────────────────────────────────────────
        var jwtSection = configuration.GetSection(JwtOptions.SectionName);
        var jwtOptions = jwtSection.Get<JwtOptions>()
            ?? throw new InvalidOperationException("JWT options are not configured.");

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtOptions.Issuer,
                ValidAudience = jwtOptions.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
                ClockSkew = TimeSpan.FromSeconds(30),
            };
        });

        // ── RBAC Policies ─────────────────────────────────────────────────────
        services.AddAuthorizationBuilder()
            .AddPolicy("Developer", p => p.RequireRole("Developer"))
            .AddPolicy("HR", p => p.RequireRole("HR", "ApprovedHR"))
            .AddPolicy("ApprovedHR", p => p.RequireRole("ApprovedHR"))
            .AddPolicy("Admin", p => p.RequireRole("Admin"));

        return services;
    }
}
