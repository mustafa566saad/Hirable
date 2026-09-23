namespace Hirable.Application.Common.Interfaces;

/// <summary>
/// Exposes identity information about the currently authenticated HTTP caller.
/// </summary>
public interface ICurrentUserService
{
    /// <summary>The authenticated user's Id. Null if the request is anonymous.</summary>
    Guid? UserId { get; }

    /// <summary>The authenticated user's email claim.</summary>
    string? Email { get; }

    /// <summary>True when the user has confirmed their email address (read from JWT claim).</summary>
    bool EmailConfirmed { get; }

    /// <summary>All role claims for the current user.</summary>
    IReadOnlyList<string> Roles { get; }

    /// <summary>True when the request carries a valid, authenticated identity.</summary>
    bool IsAuthenticated { get; }

    /// <summary>True when the current user holds the specified role.</summary>
    bool IsInRole(string role);
}
