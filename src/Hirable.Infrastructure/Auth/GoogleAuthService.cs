using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Hirable.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hirable.Infrastructure.Auth;

public sealed class GoogleAuthOptions
{
    public const string SectionName = "GoogleAuth";

    /// <summary>Google OAuth 2.0 Client ID used to verify the token audience (aud).</summary>
    public string ClientId { get; set; } = string.Empty;
}

public sealed class GoogleAuthService : IGoogleAuthService, IDisposable
{
    private const string TokenInfoEndpoint = "https://oauth2.googleapis.com/tokeninfo?id_token=";

    private readonly HttpClient _httpClient;
    private readonly GoogleAuthOptions _options;
    private readonly ILogger<GoogleAuthService> _logger;

    public GoogleAuthService(
        IOptions<GoogleAuthOptions> options,
        ILogger<GoogleAuthService> logger,
        HttpClient? httpClient = null)
    {
        _options = options.Value;
        _logger = logger;
        _httpClient = httpClient ?? new HttpClient(new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(2)
        });
    }

    public async Task<GoogleUserInfo?> ValidateIdTokenAsync(string idToken, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(idToken))
            return null;

        if (string.IsNullOrWhiteSpace(_options.ClientId))
        {
            _logger.LogError("GoogleAuth:ClientId is not configured; failing closed on Google ID token verification.");
            return null;
        }

        try
        {
            var url = $"{TokenInfoEndpoint}{Uri.EscapeDataString(idToken)}";
            using var response = await _httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
                return null;

            var payload = await response.Content.ReadFromJsonAsync<GoogleTokenInfoResponse>(ct);
            if (payload is null || string.IsNullOrWhiteSpace(payload.Subject) || string.IsNullOrWhiteSpace(payload.Email))
                return null;

            if (!string.Equals(payload.Audience, _options.ClientId, StringComparison.Ordinal))
            {
                _logger.LogWarning("Google ID token audience mismatch.");
                return null;
            }

            if (!long.TryParse(payload.Expiration, out var expUnix) ||
                DateTimeOffset.FromUnixTimeSeconds(expUnix) <= DateTimeOffset.UtcNow)
            {
                return null;
            }

            var emailVerified = string.Equals(payload.EmailVerified, "true", StringComparison.OrdinalIgnoreCase);

            return new GoogleUserInfo(
                Subject: payload.Subject,
                Email: payload.Email,
                EmailVerified: emailVerified,
                FirstName: payload.GivenName ?? string.Empty,
                LastName: payload.FamilyName ?? string.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to validate Google ID token.");
            return null;
        }
    }

    public void Dispose() => _httpClient.Dispose();

    private sealed record GoogleTokenInfoResponse(
        [property: JsonPropertyName("sub")] string? Subject,
        [property: JsonPropertyName("email")] string? Email,
        [property: JsonPropertyName("email_verified")] string? EmailVerified,
        [property: JsonPropertyName("aud")] string? Audience,
        [property: JsonPropertyName("exp")] string? Expiration,
        [property: JsonPropertyName("given_name")] string? GivenName,
        [property: JsonPropertyName("family_name")] string? FamilyName);
}
