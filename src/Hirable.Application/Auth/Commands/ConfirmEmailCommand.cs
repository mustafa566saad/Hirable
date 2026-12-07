using FluentValidation;
using Hirable.Application.Common.Exceptions;
using Hirable.Core.Entities.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Hirable.Application.Auth.Commands;

// ── Command ───────────────────────────────────────────────────────────────────

/// <summary>Confirms a user's email address via the token sent during registration.</summary>
public record ConfirmEmailCommand(Guid UserId, string Token) : IRequest;

// ── Validator ─────────────────────────────────────────────────────────────────

public sealed class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Token).NotEmpty();
    }
}

// ── Handler ───────────────────────────────────────────────────────────────────

public sealed class ConfirmEmailCommandHandler(UserManager<ApplicationUser> userManager)
    : IRequestHandler<ConfirmEmailCommand>
{
    public async Task Handle(ConfirmEmailCommand request, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(request.UserId.ToString())
            ?? throw new NotFoundException("User", request.UserId);

        if (user.EmailConfirmed)
            return; // Already confirmed — idempotent

        var result = await userManager.ConfirmEmailAsync(user, request.Token);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new BusinessRuleException($"Email confirmation failed: {errors}");
        }
    }
}
