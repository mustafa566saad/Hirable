using Hirable.Application.Auth.Commands;
using Hirable.Application.Auth.Dtos;
using Hirable.Application.Auth.Queries;
using Hirable.Application.Common.Configuration;
using Hirable.Filters;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Hirable.Controllers;

/// <summary>
/// Handles all authentication operations: registration, login, token refresh, logout, email confirmation.
/// Exception handling is delegated to <see cref="Hirable.Middleware.ExceptionHandlingMiddleware"/>.
/// </summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController(ISender sender) : ControllerBase
{
    // ── POST /api/auth/register/developer ─────────────────────────────────────

    /// <summary>Register a new developer account. Sends an email confirmation link without leaking account existence.</summary>
    /// <response code="202">Registration request accepted.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="429">Too many requests.</response>
    [HttpPost("register/developer")]
    [EnableRateLimiting("auth-preauth")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(RegistrationResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<RegistrationResponse>> RegisterDeveloper(
        [FromBody] RegisterDeveloperCommand command,
        CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return Accepted(result);
    }

    // ── POST /api/auth/register/company ───────────────────────────────────────

    /// <summary>Register a new company / HR account. KYC status starts as Pending.</summary>
    /// <response code="202">Registration request accepted.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="429">Too many requests.</response>
    [HttpPost("register/company")]
    [EnableRateLimiting("auth-preauth")]
    [RequireFeature(FeatureFlag.B2B)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(RegistrationResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<RegistrationResponse>> RegisterCompany(
        [FromBody] RegisterCompanyCommand command,
        CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return Accepted(result);
    }

    // ── POST /api/auth/login ──────────────────────────────────────────────────

    /// <summary>Authenticate with email and password. Returns JWT access + refresh tokens.</summary>
    /// <response code="200">Login successful.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="401">Invalid credentials or account locked.</response>
    [HttpPost("login")]
    [EnableRateLimiting("auth-preauth")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginCommand command,
        CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    // ── POST /api/auth/google ─────────────────────────────────────────────────

    /// <summary>Authenticate or register a developer using a Google / Gmail ID token.</summary>
    /// <response code="200">Authentication successful. Returns JWT access + refresh tokens.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="401">Invalid or unverified Google ID token.</response>
    [HttpPost("google")]
    [EnableRateLimiting("auth-preauth")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> GoogleLogin(
        [FromBody] GoogleLoginCommand command,
        CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    // ── POST /api/auth/refresh ────────────────────────────────────────────────

    /// <summary>Exchange a valid refresh token for a new access + refresh token pair (rotation).</summary>
    /// <response code="200">Tokens refreshed successfully.</response>
    /// <response code="401">Refresh token invalid or expired.</response>
    [HttpPost("refresh")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Refresh(
        [FromBody] RefreshTokenCommand command,
        CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    // ── POST /api/auth/logout ─────────────────────────────────────────────────

    /// <summary>Revoke the current refresh token, terminating the session.</summary>
    /// <response code="204">Logged out successfully.</response>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutCommand command,
        CancellationToken ct)
    {
        await sender.Send(command, ct);
        return NoContent();
    }

    // ── POST /api/auth/confirm-email ──────────────────────────────────────────

    /// <summary>Confirm email address using the userId and token submitted via POST body.</summary>
    /// <response code="200">Email confirmed successfully.</response>
    /// <response code="400">Invalid or expired confirmation token.</response>
    [HttpPost("confirm-email")]
    [EnableRateLimiting("auth-preauth")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail(
        [FromBody] ConfirmEmailCommand command,
        CancellationToken ct)
    {
        await sender.Send(command, ct);
        return Ok(new { message = "Email confirmed successfully." });
    }

    // ── POST /api/auth/resend-confirmation ────────────────────────────────────

    /// <summary>
    /// Re-send the email confirmation link.
    /// Always returns 204 regardless of whether the email exists (prevents user enumeration).
    /// </summary>
    /// <response code="204">Request processed — if the email exists and is unconfirmed, a new link has been sent.</response>
    /// <response code="400">Validation failed (invalid email format).</response>
    [HttpPost("resend-confirmation")]
    [EnableRateLimiting("auth-preauth")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResendConfirmation(
        [FromBody] ResendConfirmationEmailCommand command,
        CancellationToken ct)
    {
        await sender.Send(command, ct);
        return NoContent();
    }

    // ── GET /api/auth/me ──────────────────────────────────────────────────────

    /// <summary>Get the currently authenticated user's identity information.</summary>
    /// <response code="200">Returns user info and roles.</response>
    /// <response code="401">Not authenticated.</response>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserInfoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserInfoDto>> Me(CancellationToken ct)
    {
        var result = await sender.Send(new GetCurrentUserQuery(), ct);
        return Ok(result);
    }
}
