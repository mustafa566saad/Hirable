using Hirable.Application.Auth.Dtos;
using Hirable.Application.Common.Interfaces;
using MediatR;

namespace Hirable.Application.Auth.Queries;

// ── Query ─────────────────────────────────────────────────────────────────────

/// <summary>Returns identity info for the currently authenticated user.</summary>
public record GetCurrentUserQuery : IRequest<UserInfoDto>;

// ── Handler ───────────────────────────────────────────────────────────────────

/// <summary>
/// Reads all user info directly from the JWT Claims Principal — zero database calls.
/// The <c>email_verified</c> claim is embedded in the access token at login/register time,
/// and refreshed automatically on the next token rotation (refresh).
/// </summary>
public sealed class GetCurrentUserQueryHandler(ICurrentUserService currentUser)
    : IRequestHandler<GetCurrentUserQuery, UserInfoDto>
{
    public Task<UserInfoDto> Handle(GetCurrentUserQuery request, CancellationToken ct)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
            throw new UnauthorizedAccessException("User is not authenticated.");

        return Task.FromResult(new UserInfoDto(
            Id: currentUser.UserId.Value,
            Email: currentUser.Email!,
            EmailConfirmed: currentUser.EmailConfirmed,
            Roles: currentUser.Roles.ToArray()));
    }
}
