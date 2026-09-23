using FluentValidation;
using Hirable.Application.Common.Interfaces;
using MediatR;

namespace Hirable.Application.Auth.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

/// <summary>
/// Revokes the supplied refresh token, effectively logging out the session.
/// The access token remains valid until its natural expiry (15 min TTL).
/// </summary>
public record LogoutCommand(string RefreshToken) : IRequest;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class LogoutCommandHandler(ITokenService tokenService)
    : IRequestHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand request, CancellationToken ct)
    {
        // Best-effort revocation — if the token doesn't exist, that's fine
        await tokenService.RevokeRefreshTokenAsync(request.RefreshToken, ct);
    }
}
