using Hirable.Application.Tracks.Commands;
using Hirable.Application.Tracks.Dtos;
using Hirable.Application.Tracks.Queries;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hirable.Controllers.Developer;

/// <summary>
/// Endpoints for exploring and managing learning tracks (career roadmaps) and their curriculum.
/// </summary>
[ApiController]
[Route("api/tracks")]
[Produces("application/json")]
public sealed class LearningTracksController(ISender sender) : ControllerBase
{
    // ── Public Track Endpoints ────────────────────────────────────────────────

    /// <summary>List all active learning tracks.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<TrackSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TrackSummaryDto>>> GetAll(
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default)
    {
        var allowInactive = includeInactive && User.IsInRole("Admin");
        var result = await sender.Send(new GetAllTracksQuery(allowInactive), ct);
        return Ok(result);
    }

    /// <summary>Get track curriculum by numeric ID.</summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TrackDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TrackDetailDto>> GetById([FromRoute] int id, CancellationToken ct)
    {
        var result = await sender.Send(new GetTrackByIdQuery(id), ct);
        return Ok(result);
    }

    /// <summary>Get track curriculum by URL-safe slug.</summary>
    [HttpGet("{slug}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TrackDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TrackDetailDto>> GetBySlug([FromRoute] string slug, CancellationToken ct)
    {
        var result = await sender.Send(new GetTrackBySlugQuery(slug), ct);
        return Ok(result);
    }

    // ── Admin Track Endpoints ─────────────────────────────────────────────────

    /// <summary>Create a new learning track (Admin only).</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(TrackSummaryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TrackSummaryDto>> Create(
        [FromBody] CreateTrackCommand command,
        CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>Update an existing learning track (Admin only).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(TrackSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TrackSummaryDto>> Update(
        [FromRoute] int id,
        [FromBody] UpdateTrackRequest request,
        CancellationToken ct)
    {
        var command = new UpdateTrackCommand(
            id,
            request.Name,
            request.Slug,
            request.Description,
            request.IconUrl,
            request.IsActive);

        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    /// <summary>Delete or deactivate a learning track (Admin only).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken ct)
    {
        await sender.Send(new DeleteTrackCommand(id), ct);
        return NoContent();
    }

    // ── Track Skills Curriculum Management (Admin) ────────────────────────────

    /// <summary>Add a skill to the curriculum sequence of a track (Admin only).</summary>
    [HttpPost("{id:int}/skills")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(TrackSkillDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TrackSkillDetailDto>> AddSkillToTrack(
        [FromRoute] int id,
        [FromBody] AddSkillToTrackRequest request,
        CancellationToken ct)
    {
        var command = new AddSkillToTrackCommand(id, request.SkillId, request.StageOrder, request.IsMandatory);
        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    /// <summary>Remove a skill from a track's curriculum sequence (Admin only).</summary>
    [HttpDelete("{id:int}/skills/{skillId:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveSkillFromTrack(
        [FromRoute] int id,
        [FromRoute] int skillId,
        CancellationToken ct)
    {
        await sender.Send(new RemoveSkillFromTrackCommand(id, skillId), ct);
        return NoContent();
    }

    // ── Learning Resources Management (Admin) ─────────────────────────────────

    /// <summary>Attach a curated learning resource to a track skill (Admin only).</summary>
    [HttpPost("skills/{trackSkillId:int}/resources")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(RoadmapResourceDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoadmapResourceDto>> AddResource(
        [FromRoute] int trackSkillId,
        [FromBody] AddResourceRequest request,
        CancellationToken ct)
    {
        var command = new AddRoadmapResourceCommand(
            trackSkillId,
            request.Title,
            request.Url,
            request.ResourceType,
            request.SortOrder);

        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    /// <summary>Remove a learning resource (Admin only).</summary>
    [HttpDelete("resources/{resourceId:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteResource([FromRoute] int resourceId, CancellationToken ct)
    {
        await sender.Send(new DeleteRoadmapResourceCommand(resourceId), ct);
        return NoContent();
    }
}

public record UpdateTrackRequest(
    string Name,
    string? Slug,
    string? Description,
    string? IconUrl,
    bool IsActive = true);

public record AddSkillToTrackRequest(
    int SkillId,
    int? StageOrder = null,
    bool IsMandatory = true);

public record AddResourceRequest(
    string Title,
    string Url,
    ResourceType ResourceType,
    int SortOrder = 0);
