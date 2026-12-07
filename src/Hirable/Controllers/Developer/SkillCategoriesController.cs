using Hirable.Application.Catalog.Commands;
using Hirable.Application.Catalog.Dtos;
using Hirable.Application.Catalog.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hirable.Controllers.Developer;

/// <summary>
/// Endpoints for managing skill categories.
/// </summary>
[ApiController]
[Route("api/skill-categories")]
[Produces("application/json")]
public sealed class SkillCategoriesController(ISender sender) : ControllerBase
{
    /// <summary>List all active skill categories ordered by display order.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<CategoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CategoryDto>>> GetAll(CancellationToken ct)
    {
        var result = await sender.Send(new GetAllCategoriesQuery(), ct);
        return Ok(result);
    }

    /// <summary>Get a skill category by ID.</summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CategoryDto>> GetById([FromRoute] int id, CancellationToken ct)
    {
        var result = await sender.Send(new GetCategoryByIdQuery(id), ct);
        return Ok(result);
    }

    /// <summary>Create a new skill category (Admin only).</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CategoryDto>> Create(
        [FromBody] CreateSkillCategoryCommand command,
        CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>Update an existing skill category (Admin only).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CategoryDto>> Update(
        [FromRoute] int id,
        [FromBody] UpdateSkillCategoryRequest request,
        CancellationToken ct)
    {
        var command = new UpdateSkillCategoryCommand(id, request.Name, request.IconUrl, request.SortOrder);
        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    /// <summary>Delete a skill category (Admin only).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken ct)
    {
        await sender.Send(new DeleteSkillCategoryCommand(id), ct);
        return NoContent();
    }
}

public record UpdateSkillCategoryRequest(string Name, string? IconUrl, int SortOrder);
