using System.Collections.Concurrent;
using Hirable.Application.Auth.Commands;
using Hirable.Application.Common.Interfaces;
using Hirable.Core.Entities.Identity;
using Hirable.EF;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Hirable.IntegrationTests;

public class AuthSecurityIntegrationTests
{
    private static ServiceProvider BuildIdentityProvider(string dbName)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task SeedRolesAsync_WithoutConfig_SeedsRolesOnlyAndNoHardcodedAdmin()
    {
        await using var sp = BuildIdentityProvider(nameof(SeedRolesAsync_WithoutConfig_SeedsRolesOnlyAndNoHardcodedAdmin));

        await sp.SeedRolesAsync();

        using var scope = sp.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        Assert.True(await roleManager.RoleExistsAsync("Developer"));
        Assert.True(await roleManager.RoleExistsAsync("HR"));
        Assert.True(await roleManager.RoleExistsAsync("ApprovedHR"));
        Assert.True(await roleManager.RoleExistsAsync("Admin"));

        Assert.Empty(await userManager.GetUsersInRoleAsync("Admin"));
        Assert.Null(await userManager.FindByEmailAsync("m.msaad566j@gmail.com"));
        Assert.Null(await userManager.FindByNameAsync("Mustafa_Saad"));
    }

    [Fact]
    public async Task SeedRolesAsync_WithConfig_BootstrapsOnceAndDoesNotReElevateRevokedAdmin()
    {
        await using var sp = BuildIdentityProvider(nameof(SeedRolesAsync_WithConfig_BootstrapsOnceAndDoesNotReElevateRevokedAdmin));
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SeedAdmin:Email"] = "ops-admin@example.invalid",
                ["SeedAdmin:UserName"] = "ops_admin",
                ["SeedAdmin:Password"] = "StrongPass123!@"
            })
            .Build();

        await sp.SeedRolesAsync(config);

        using (var scope = sp.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var admin = await userManager.FindByEmailAsync("ops-admin@example.invalid");
            Assert.NotNull(admin);
            Assert.True(await userManager.IsInRoleAsync(admin, "Admin"));

            // Simulate revoking Admin role from that account
            await userManager.RemoveFromRoleAsync(admin, "Admin");
        }

        // Re-running startup seeding must NOT silently re-elevate an existing user
        await sp.SeedRolesAsync(config);

        using (var verifyScope = sp.CreateScope())
        {
            var userManager = verifyScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByEmailAsync("ops-admin@example.invalid");
            Assert.NotNull(user);
            Assert.False(await userManager.IsInRoleAsync(user, "Admin"));
        }
    }

    [Fact]
    public async Task GoogleLogin_ExistingPrivilegedOrUnlinkedAccountByEmail_IsRejected()
    {
        await using var sp = BuildIdentityProvider(nameof(GoogleLogin_ExistingPrivilegedOrUnlinkedAccountByEmail_IsRejected));
        await sp.SeedRolesAsync();

        using var scope = sp.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        var admin = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = "admin@example.invalid",
            Email = "admin@example.invalid",
            EmailConfirmed = true
        };
        await userManager.CreateAsync(admin, "StrongPass123!@");
        await userManager.AddToRoleAsync(admin, "Admin");

        var handler = new GoogleLoginCommandHandler(
            new StubGoogleAuthService(new GoogleUserInfo("google-sub-admin", "admin@example.invalid", true, "A", "B")),
            userManager,
            new StubTokenService(),
            db,
            NullLogger<GoogleLoginCommandHandler>.Instance);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(new GoogleLoginCommand("token"), CancellationToken.None));

        Assert.Empty(await userManager.GetLoginsAsync(admin));
    }

    [Fact]
    public async Task GoogleLogin_MismatchedSubjectForLinkedEmail_IsRejected()
    {
        await using var sp = BuildIdentityProvider(nameof(GoogleLogin_MismatchedSubjectForLinkedEmail_IsRejected));
        await sp.SeedRolesAsync();

        using var scope = sp.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var tokenService = new StubTokenService();

        var registerHandler = new GoogleLoginCommandHandler(
            new StubGoogleAuthService(new GoogleUserInfo("sub-original", "dev@example.invalid", true, "Dev", "One")),
            userManager,
            tokenService,
            db,
            NullLogger<GoogleLoginCommandHandler>.Instance);

        var firstAuth = await registerHandler.Handle(new GoogleLoginCommand("token-1"), CancellationToken.None);
        Assert.Contains("Developer", firstAuth.Roles);

        // Same email, different Google subject (sub-attacker) must NOT attach or sign in
        var hijackHandler = new GoogleLoginCommandHandler(
            new StubGoogleAuthService(new GoogleUserInfo("sub-attacker", "dev@example.invalid", true, "Eve", "Attacker")),
            userManager,
            tokenService,
            db,
            NullLogger<GoogleLoginCommandHandler>.Instance);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => hijackHandler.Handle(new GoogleLoginCommand("token-2"), CancellationToken.None));
    }

    [Fact]
    public async Task RefreshToken_LockedOutUser_IsRejectedAndTokenConsumed()
    {
        await using var sp = BuildIdentityProvider(nameof(RefreshToken_LockedOutUser_IsRejectedAndTokenConsumed));
        await sp.SeedRolesAsync();

        using var scope = sp.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = "locked@example.invalid",
            Email = "locked@example.invalid",
            EmailConfirmed = true,
            LockoutEnabled = true,
            LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(30)
        };
        await userManager.CreateAsync(user, "StrongPass123!@");
        await userManager.AddToRoleAsync(user, "Developer");

        var tokenService = new StubTokenService();
        var refreshToken = await tokenService.GenerateRefreshTokenAsync(user.Id);

        var handler = new RefreshTokenCommandHandler(tokenService, userManager);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(new RefreshTokenCommand(refreshToken), CancellationToken.None));

        // Ensure refresh token was consumed atomically on attempt
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(new RefreshTokenCommand(refreshToken), CancellationToken.None));
    }

    [Fact]
    public async Task GoogleLogin_ValidLinkedDeveloper_LogsInWithSameSubject()
    {
        await using var sp = BuildIdentityProvider(nameof(GoogleLogin_ValidLinkedDeveloper_LogsInWithSameSubject));
        await sp.SeedRolesAsync();

        using var scope = sp.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var tokenService = new StubTokenService();

        var handler = new GoogleLoginCommandHandler(
            new StubGoogleAuthService(new GoogleUserInfo("sub-dev-1", "gooddev@example.invalid", true, "Good", "Dev")),
            userManager,
            tokenService,
            db,
            NullLogger<GoogleLoginCommandHandler>.Instance);

        var first = await handler.Handle(new GoogleLoginCommand("t1"), CancellationToken.None);
        var second = await handler.Handle(new GoogleLoginCommand("t2"), CancellationToken.None);

        Assert.Equal(["Developer"], first.Roles);
        Assert.Equal(["Developer"], second.Roles);
        Assert.Single(await db.DeveloperProfiles.ToListAsync());
    }

    private sealed class StubGoogleAuthService(GoogleUserInfo? info) : IGoogleAuthService
    {
        public Task<GoogleUserInfo?> ValidateIdTokenAsync(string idToken, CancellationToken ct = default)
            => Task.FromResult(info);
    }

    private sealed class StubTokenService : ITokenService
    {
        private readonly ConcurrentDictionary<string, Guid> _refreshTokens = new();
        public TimeSpan AccessTokenExpiry => TimeSpan.FromMinutes(15);

        public string GenerateAccessToken(ApplicationUser user, IList<string> roles)
            => $"jwt-{user.Id}-{string.Join(",", roles)}";

        public Task<string> GenerateRefreshTokenAsync(Guid userId, CancellationToken ct = default)
        {
            var token = Guid.NewGuid().ToString("N");
            _refreshTokens[token] = userId;
            return Task.FromResult(token);
        }

        public Task<Guid> ValidateRefreshTokenAsync(string refreshToken, CancellationToken ct = default)
            => _refreshTokens.TryGetValue(refreshToken, out var uid)
                ? Task.FromResult(uid)
                : throw new UnauthorizedAccessException("Invalid refresh token.");

        public Task<Guid> ConsumeRefreshTokenAsync(string refreshToken, CancellationToken ct = default)
            => _refreshTokens.TryRemove(refreshToken, out var uid)
                ? Task.FromResult(uid)
                : throw new UnauthorizedAccessException("Invalid refresh token.");

        public Task RevokeRefreshTokenAsync(string refreshToken, CancellationToken ct = default)
        {
            _refreshTokens.TryRemove(refreshToken, out _);
            return Task.CompletedTask;
        }
    }
}
