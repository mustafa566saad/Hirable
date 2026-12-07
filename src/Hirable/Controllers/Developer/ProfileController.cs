using Hirable.Application.Developers.Commands;
using Hirable.Application.Developers.Dtos;
using Hirable.Application.Developers.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hirable.Controllers.Developer;

/// <summary>
/// Endpoints for managing the developer's profile and claimed/verified skills.
/// </summary>
[ApiController]
[Route("api/developer")]
[Produces("application/json")]
public sealed class ProfileController(ISender sender) : ControllerBase
{
    // ── Profile Endpoints ─────────────────────────────────────────────────────

    /// <summary>Get the profile of the currently authenticated developer.</summary>
    [HttpGet("profile")]
    [Authorize(Roles = "Developer")]
    [ProducesResponseType(typeof(DeveloperProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeveloperProfileDto>> GetMyProfile(CancellationToken ct)
    {
        var result = await sender.Send(new GetMyProfileQuery(), ct);
        return Ok(result);
    }

    /// <summary>Update the authenticated developer's profile information.</summary>
    [HttpPut("profile")]
    [Authorize(Roles = "Developer")]
    [ProducesResponseType(typeof(DeveloperProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeveloperProfileDto>> UpdateProfile(
        [FromBody] UpdateDeveloperProfileCommand command,
        CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    /// <summary>Get a developer's public profile by their candidate number.</summary>
    [HttpGet("profile/{candidateNumber}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PublicProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublicProfileDto>> GetPublicProfile(
        [FromRoute] string candidateNumber,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetPublicProfileQuery(candidateNumber), ct);
        return Ok(result);
    }

    // ── Skills Endpoints ──────────────────────────────────────────────────────

    /// <summary>List all skills claimed or verified for the authenticated developer.</summary>
    [HttpGet("skills")]
    [Authorize(Roles = "Developer")]
    [ProducesResponseType(typeof(List<DeveloperSkillDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<DeveloperSkillDto>>> GetMySkills(CancellationToken ct)
    {
        var result = await sender.Send(new GetMySkillsQuery(), ct);
        return Ok(result);
    }

    /// <summary>Claim a skill for the authenticated developer (starts as Unverified).</summary>
    [HttpPost("skills")]
    [Authorize(Roles = "Developer")]
    [ProducesResponseType(typeof(DeveloperSkillDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DeveloperSkillDto>> AddSkill(
        [FromBody] AddSkillRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(new AddDeveloperSkillCommand(request.SkillId), ct);
        return CreatedAtAction(nameof(GetMySkills), result);
    }

    /// <summary>Remove a skill from the authenticated developer's profile.</summary>
    [HttpDelete("skills/{skillId:int}")]
    [Authorize(Roles = "Developer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveSkill(
        [FromRoute] int skillId,
        CancellationToken ct)
    {
        await sender.Send(new RemoveDeveloperSkillCommand(skillId), ct);
        return NoContent();
    }
}

public record AddSkillRequest(int SkillId);
