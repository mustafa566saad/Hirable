using FluentValidation;
using Hirable.Application.Auth.Dtos;
using Hirable.Application.Common.Interfaces;
using Hirable.Core.Entities.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Hirable.Application.Auth.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

/// <summary>
/// Rotates a refresh token: validates the old one, revokes it,
/// and returns a new access + refresh token pair.
/// </summary>
public record RefreshTokenCommand(string RefreshToken) : IRequest<AuthResponse>;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class RefreshTokenCommandHandler(
    ITokenService tokenService,
    UserManager<ApplicationUser> userManager)
    : IRequestHandler<RefreshTokenCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(RefreshTokenCommand request, CancellationToken ct)
    {
        // 1. Validate old refresh token → get owner's userId
        var userId = await tokenService.ValidateRefreshTokenAsync(request.RefreshToken, ct);

        // 2. Revoke old token (rotation — prevents replay attacks)
        await tokenService.RevokeRefreshTokenAsync(request.RefreshToken, ct);

        // 3. Load user
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new UnauthorizedAccessException("User not found.");

        // 4. Issue new token pair
        var roles = await userManager.GetRolesAsync(user);
        var newAccessToken = tokenService.GenerateAccessToken(user, roles);
        var newRefreshToken = await tokenService.GenerateRefreshTokenAsync(user.Id, ct);

        return new AuthResponse(
            AccessToken: newAccessToken,
            RefreshToken: newRefreshToken,
            ExpiresAt: DateTimeOffset.UtcNow.Add(tokenService.AccessTokenExpiry),
            Roles: roles.ToArray());
    }
}
