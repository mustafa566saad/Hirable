using Hirable.Application.Catalog.Commands;
using Hirable.Application.Catalog.Dtos;
using Hirable.Application.Catalog.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hirable.Controllers.Developer;

/// <summary>
/// Endpoints for exploring and managing technology skills.
/// </summary>
[ApiController]
[Route("api/skills")]
[Produces("application/json")]
public sealed class SkillsController(ISender sender) : ControllerBase
{
    /// <summary>Search and list skills with optional category and keyword filters.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<SkillSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<SkillSummaryDto>>> GetAll(
        [FromQuery] int? categoryId,
        [FromQuery] string? search,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default)
    {
        var allowInactive = includeInactive && User.IsInRole("Admin");
        var result = await sender.Send(new GetAllSkillsQuery(categoryId, search, allowInactive), ct);
        return Ok(result);
    }

    /// <summary>Get skill details by numeric ID.</summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SkillDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SkillDto>> GetById([FromRoute] int id, CancellationToken ct)
    {
        var result = await sender.Send(new GetSkillByIdQuery(id), ct);
        return Ok(result);
    }

    /// <summary>Get skill details by URL-friendly slug.</summary>
    [HttpGet("{slug}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SkillDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SkillDto>> GetBySlug([FromRoute] string slug, CancellationToken ct)
    {
        var result = await sender.Send(new GetSkillBySlugQuery(slug), ct);
        return Ok(result);
    }

    /// <summary>Create a new skill (Admin only).</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(SkillDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SkillDto>> Create(
        [FromBody] CreateSkillCommand command,
        CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>Update an existing skill (Admin only).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(SkillDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SkillDto>> Update(
        [FromRoute] int id,
        [FromBody] UpdateSkillRequest request,
        CancellationToken ct)
    {
        var command = new UpdateSkillCommand(
            id,
            request.CategoryId,
            request.Name,
            request.Slug,
            request.Description,
            request.IconUrl,
            request.DifficultyTier,
            request.IsActive);

        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    /// <summary>Delete or deactivate a skill (Admin only).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken ct)
    {
        await sender.Send(new DeleteSkillCommand(id), ct);
        return NoContent();
    }
}

public record UpdateSkillRequest(
    int CategoryId,
    string Name,
    string? Slug,
    string? Description,
    string? IconUrl,
    int DifficultyTier,
    bool IsActive = true);
