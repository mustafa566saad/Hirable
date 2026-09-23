using System.Security.Claims;
using Hirable.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Hirable.Infrastructure.Auth;

/// <summary>
/// Reads identity information from the current HTTP request's <see cref="ClaimsPrincipal"/>.
/// </summary>
public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    /// <inheritdoc />
    public Guid? UserId
    {
        get
        {
            var sub = Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                   ?? Principal?.FindFirstValue("sub");
            return Guid.TryParse(sub, out var id) ? id : null;
        }
    }

    /// <inheritdoc />
    public string? Email => Principal?.FindFirstValue(ClaimTypes.Email)
                         ?? Principal?.FindFirstValue("email");

    /// <inheritdoc />
    public bool EmailConfirmed
    {
        get
        {
            var val = Principal?.FindFirstValue("email_verified");
            return bool.TryParse(val, out var result) && result;
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Roles =>
        Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList()
        ?? [];

    /// <inheritdoc />
    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    /// <inheritdoc />
    public bool IsInRole(string role) => Principal?.IsInRole(role) ?? false;
}
