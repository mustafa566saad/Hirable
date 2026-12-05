using System.Collections.Concurrent;
using System.Net;
using System.Text;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Common.Security;
using Hirable.Infrastructure;
using Hirable.Infrastructure.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Hirable.UnitTests;

public class AuthSecurityTests
{
    [Fact]
    public async Task GoogleAuthService_EmptyClientId_FailsClosed()
    {
        var json = """{"sub":"sub-1","email":"u@gmail.com","email_verified":"true","aud":"some-other-app","exp":"4102444800"}""";
        var service = new GoogleAuthService(
            Options.Create(new GoogleAuthOptions { ClientId = string.Empty }),
            NullLogger<GoogleAuthService>.Instance,
            new HttpClient(new StubHandler(json)));

        var result = await service.ValidateIdTokenAsync("dummy-id-token");

        Assert.Null(result);
    }

    [Fact]
    public async Task GoogleAuthService_MissingOrInvalidExp_FailsClosed()
    {
        var json = """{"sub":"sub-1","email":"u@gmail.com","email_verified":"true","aud":"my-client","exp":"not-a-number"}""";
        var service = new GoogleAuthService(
            Options.Create(new GoogleAuthOptions { ClientId = "my-client" }),
            NullLogger<GoogleAuthService>.Instance,
            new HttpClient(new StubHandler(json)));

        var result = await service.ValidateIdTokenAsync("dummy-id-token");

        Assert.Null(result);
    }

    [Fact]
    public async Task GoogleAuthService_MatchingAudienceAndFutureExp_ReturnsUserInfo()
    {
        var futureExp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
        var json = $$$"""{"sub":"sub-1","email":"u@gmail.com","email_verified":"true","aud":"my-client","exp":"{{{futureExp}}}","given_name":"A","family_name":"B"}""";
        var service = new GoogleAuthService(
            Options.Create(new GoogleAuthOptions { ClientId = "my-client" }),
            NullLogger<GoogleAuthService>.Instance,
            new HttpClient(new StubHandler(json)));

        var result = await service.ValidateIdTokenAsync("dummy-id-token");

        Assert.NotNull(result);
        Assert.Equal("sub-1", result.Subject);
        Assert.Equal("u@gmail.com", result.Email);
        Assert.True(result.EmailVerified);
    }

    [Theory]
    [InlineData("CHANGE_ME_TO_A_STRONG_32+_CHARACTER_SECRET_KEY_IN_PRODUCTION")]
    [InlineData("REPLACE_WITH_32_PLUS_CHAR_SECRET_KEY")]
    [InlineData("too-short-secret")]
    public void ValidateJwtOptions_ProductionRejectsPlaceholderOrShortKeys(string secretKey)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "https://api.hirable.io",
                ["Jwt:Audience"] = "https://hirable.io",
                ["Jwt:SecretKey"] = secretKey
            })
            .Build();

        Assert.Throws<InvalidOperationException>(
            () => DependencyInjection.ValidateJwtOptions(config, new FakeHostEnvironment("Production")));
    }

    [Fact]
    public void ValidateJwtOptions_ProductionAcceptsStrongSecret()
    {
        var strongSecret = Convert.ToBase64String(Encoding.UTF8.GetBytes("A_Strong_Random_256_Bit_Key_For_Production_Testing_Only_99!"));
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "https://api.hirable.io",
                ["Jwt:Audience"] = "https://hirable.io",
                ["Jwt:SecretKey"] = strongSecret
            })
            .Build();

        var opts = DependencyInjection.ValidateJwtOptions(config, new FakeHostEnvironment("Production"));

        Assert.Equal(strongSecret, opts.SecretKey);
    }

    [Fact]
    public async Task JwtTokenService_ConsumeRefreshTokenAsync_IsSingleUseUnderConcurrency()
    {
        var cache = new AtomicInMemoryCache();
        var tokenService = new JwtTokenService(
            Options.Create(new JwtOptions
            {
                Issuer = "https://api.hirable.io",
                Audience = "https://hirable.io",
                SecretKey = "StrongTestSecretKeyWithMoreThan32BytesLength!"
            }),
            cache);

        var userId = Guid.NewGuid();
        var refreshToken = await tokenService.GenerateRefreshTokenAsync(userId);

        var tasks = Enumerable.Range(0, 8)
            .Select(_ => Task.Run(async () =>
            {
                try
                {
                    await tokenService.ConsumeRefreshTokenAsync(refreshToken);
                    return true;
                }
                catch (UnauthorizedAccessException)
                {
                    return false;
                }
            }))
            .ToArray();

        var results = await Task.WhenAll(tasks);

        Assert.Equal(1, results.Count(r => r));
        Assert.Equal(7, results.Count(r => !r));
    }

    [Fact]
    public void EmailConfirmationLinkBuilder_UsesFrontendFragmentWithoutApiGetEndpoint()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["AppUrl"] = "https://app.hirable.io/" })
            .Build();
        var userId = Guid.NewGuid();

        var link = EmailConfirmationLinkBuilder.Build(config, userId, "tok+with/chars==");

        Assert.StartsWith("https://app.hirable.io/confirm-email#userId=", link);
        Assert.DoesNotContain("/api/auth/confirm-email", link);
        Assert.DoesNotContain("?userId=", link);
    }

    private sealed class StubHandler(string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
    }

    private sealed class FakeHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "Hirable";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class AtomicInMemoryCache : ICacheService
    {
        private readonly ConcurrentDictionary<string, string> _store = new();

        public Task<string?> GetAsync(string key, CancellationToken ct = default)
            => Task.FromResult(_store.TryGetValue(key, out var val) ? val : null);

        public Task<string?> GetAndRemoveAsync(string key, CancellationToken ct = default)
            => Task.FromResult(_store.TryRemove(key, out var val) ? val : null);

        public Task SetAsync(string key, string value, TimeSpan expiry, CancellationToken ct = default)
        {
            _store[key] = value;
            return Task.CompletedTask;
        }

        public Task<bool> TrySetIfNotExistsAsync(string key, string value, TimeSpan expiry, CancellationToken ct = default)
            => Task.FromResult(_store.TryAdd(key, value));

        public Task RemoveAsync(string key, CancellationToken ct = default)
        {
            _store.TryRemove(key, out _);
            return Task.CompletedTask;
        }

        public Task<bool> ExistsAsync(string key, CancellationToken ct = default)
            => Task.FromResult(_store.ContainsKey(key));
    }
}
