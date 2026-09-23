namespace Hirable.Application.Common.Exceptions;

/// <summary>
/// Thrown when a domain business rule is violated.
/// Maps to HTTP 409 Conflict (e.g. duplicate registration, email already exists).
/// </summary>
public sealed class BusinessRuleException(string message) : Exception(message);
