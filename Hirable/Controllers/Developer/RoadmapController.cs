using Hirable.Application.Roadmaps.Commands;
using Hirable.Application.Roadmaps.Dtos;
using Hirable.Application.Roadmaps.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hirable.Controllers.Developer;

/// <summary>
/// Endpoints for managing developer learning track enrollments and interactive roadmaps.
/// </summary>
[ApiController]
[Route("api/developer/roadmaps")]
[Authorize(Roles = "Developer")]
[Produces("application/json")]
public sealed class RoadmapController(ISender sender) : ControllerBase
{
    /// <summary>List all learning track enrollments for the authenticated developer.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<DeveloperEnrollmentSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<DeveloperEnrollmentSummaryDto>>> GetMyEnrollments(CancellationToken ct)
    {
        var result = await sender.Send(new GetMyEnrollmentsQuery(), ct);
        return Ok(result);
    }

    /// <summary>Get the full interactive roadmap with sequential steps and progress for an enrollment.</summary>
    [HttpGet("{enrollmentId:guid}")]
    [ProducesResponseType(typeof(DeveloperRoadmapDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeveloperRoadmapDetailDto>> GetRoadmap(
        [FromRoute] Guid enrollmentId,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetDeveloperRoadmapQuery(enrollmentId), ct);
        return Ok(result);
    }

    /// <summary>Enroll in a career learning track. Generates personalized roadmap steps.</summary>
    [HttpPost("enroll")]
    [ProducesResponseType(typeof(DeveloperRoadmapDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeveloperRoadmapDetailDto>> Enroll(
        [FromBody] EnrollInTrackRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(new EnrollInTrackCommand(request.TrackId), ct);
        return Ok(result);
    }
}

public record EnrollInTrackRequest(int TrackId);
