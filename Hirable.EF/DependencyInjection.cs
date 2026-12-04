using Hirable.Application.Common.Interfaces;
using Hirable.Core.Entities.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hirable.EF;

/// <summary>
/// Registers EF Core, ASP.NET Core Identity, and roles into the DI container.
/// Call from Program.cs: <c>builder.Services.AddEfServices(builder.Configuration);</c>
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddEfServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── DbContext ─────────────────────────────────────────────────────────
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sql => sql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

        // Expose DbContext as IApplicationDbContext for the Application layer
        services.AddScoped<IApplicationDbContext>(sp =>
            sp.GetRequiredService<ApplicationDbContext>());

        // ── ASP.NET Core Identity ─────────────────────────────────────────────
        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
        {
            // Password rules (also enforced by FluentValidation, but Defence-in-Depth)
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredLength = 8;

            // Account settings
            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedEmail = false; // Email verification recommended, not required to login
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        return services;
    }

    /// <summary>
    /// Seeds the four application roles (Developer, HR, ApprovedHR, Admin) and optionally bootstraps
    /// an initial Administrator from configuration when no Admin account exists yet.
    /// Call once at app startup after the app is built.
    /// </summary>
    public static async Task SeedRolesAsync(
        this IServiceProvider serviceProvider,
        IConfiguration? configuration = null)
    {
        using var scope = serviceProvider.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var config = configuration ?? scope.ServiceProvider.GetService<IConfiguration>();

        string[] roles = ["Developer", "HR", "ApprovedHR", "Admin"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
        }

        // Bootstrap an initial Administrator only when no Admin exists AND explicit credentials
        // are supplied via environment/configuration secrets. Never re-elevate revoked accounts.
        var existingAdmins = await userManager.GetUsersInRoleAsync("Admin");
        if (existingAdmins.Count > 0 || config is null)
            return;

        var adminEmail = config["SeedAdmin:Email"]?.Trim();
        var adminUserName = config["SeedAdmin:UserName"]?.Trim();
        var adminPassword = config["SeedAdmin:Password"];

        if (string.IsNullOrWhiteSpace(adminEmail) ||
            string.IsNullOrWhiteSpace(adminUserName) ||
            string.IsNullOrWhiteSpace(adminPassword))
        {
            return;
        }

        var existingUser = await userManager.FindByEmailAsync(adminEmail)
            ?? await userManager.FindByNameAsync(adminUserName);
        if (existingUser is not null)
            return;

        var adminUser = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = adminUserName,
            Email = adminEmail,
            EmailConfirmed = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var createResult = await userManager.CreateAsync(adminUser, adminPassword);
        if (!createResult.Succeeded)
        {
            var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to bootstrap initial admin account: {errors}");
        }

        var roleResult = await userManager.AddToRoleAsync(adminUser, "Admin");
        if (!roleResult.Succeeded)
        {
            var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to assign Admin role to bootstrapped user: {errors}");
        }
    }
}
