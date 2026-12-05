namespace Hirable.Application.Common.Interfaces;

/// <summary>
/// Abstraction over a distributed cache (Redis in production).
/// </summary>
public interface ICacheService
{
    /// <summary>Gets a value by key. Returns null if the key does not exist or has expired.</summary>
    Task<string?> GetAsync(string key, CancellationToken ct = default);

    /// <summary>Atomically retrieves and deletes a key (single-use consumption).</summary>
    Task<string?> GetAndRemoveAsync(string key, CancellationToken ct = default);

    /// <summary>Sets a string value with an absolute expiry.</summary>
    Task SetAsync(string key, string value, TimeSpan expiry, CancellationToken ct = default);

    /// <summary>Atomically sets a key only if it does not already exist (distributed lock acquisition).</summary>
    Task<bool> TrySetIfNotExistsAsync(string key, string value, TimeSpan expiry, CancellationToken ct = default);

    /// <summary>Removes a key from the cache.</summary>
    Task RemoveAsync(string key, CancellationToken ct = default);

    /// <summary>Returns true if the key exists in the cache.</summary>
    Task<bool> ExistsAsync(string key, CancellationToken ct = default);
}
