using Hirable.Application.Common.Interfaces;
using StackExchange.Redis;

namespace Hirable.Infrastructure.Cache;

/// <summary>
/// Redis implementation of <see cref="ICacheService"/> using StackExchange.Redis.
/// </summary>
public sealed class RedisCacheService(IConnectionMultiplexer redis) : ICacheService
{
    private readonly IDatabase _db = redis.GetDatabase();

    /// <inheritdoc />
    public async Task<string?> GetAsync(string key, CancellationToken ct = default)
    {
        var value = await _db.StringGetAsync(key);
        return value.HasValue ? value.ToString() : null;
    }

    /// <inheritdoc />
    public async Task<string?> GetAndRemoveAsync(string key, CancellationToken ct = default)
    {
        var value = await _db.StringGetDeleteAsync(key);
        return value.HasValue ? value.ToString() : null;
    }

    /// <inheritdoc />
    public async Task SetAsync(string key, string value, TimeSpan expiry, CancellationToken ct = default)
    {
        await _db.StringSetAsync(key, value, expiry);
    }

    /// <inheritdoc />
    public async Task<bool> TrySetIfNotExistsAsync(string key, string value, TimeSpan expiry, CancellationToken ct = default)
    {
        return await _db.StringSetAsync(key, value, expiry, When.NotExists);
    }

    /// <inheritdoc />
    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        await _db.KeyDeleteAsync(key);
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(string key, CancellationToken ct = default)
    {
        return await _db.KeyExistsAsync(key);
    }
}
