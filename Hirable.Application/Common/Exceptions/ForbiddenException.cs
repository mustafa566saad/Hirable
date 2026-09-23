namespace Hirable.Application.Common.Exceptions;

/// <summary>
/// Thrown when an authenticated user attempts an action they are not permitted to perform.
/// Maps to HTTP 403 Forbidden.
/// </summary>
public sealed class ForbiddenException(string? message = null)
    : Exception(message ?? "You do not have permission to perform this action.");
