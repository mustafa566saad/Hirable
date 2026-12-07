using Hirable.Application.MockInterviews.Commands;
using Hirable.Application.MockInterviews.Dtos;
using Hirable.Application.MockInterviews.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hirable.Controllers.Developer;

/// <summary>
/// Endpoints for text-based AI mock interviews, interactive turns, and evaluation reports.
/// </summary>
[ApiController]
[Route("api/mock-interviews")]
[Authorize(Roles = "Developer")]
[Produces("application/json")]
public sealed class MockInterviewController(ISender sender) : ControllerBase
{
    /// <summary>Start a new AI mock interview session (subject to monthly free quota).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(MockInterviewSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MockInterviewSessionDto>> Start(
        [FromBody] StartMockInterviewRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(
            new StartMockInterviewCommand(request.TrackId, request.TargetRole, request.DifficultyLevel),
            ct);
        return Ok(result);
    }

    /// <summary>Send a candidate answer and receive the AI interviewer's follow-up question.</summary>
    [HttpPost("{id:guid}/messages")]
    [ProducesResponseType(typeof(MockInterviewTurnResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MockInterviewTurnResponseDto>> SendMessage(
        [FromRoute] Guid id,
        [FromBody] SendInterviewMessageRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(new SendInterviewMessageCommand(id, request.Message), ct);
        return Ok(result);
    }

    /// <summary>Finish the mock interview session and generate a realistic evaluation report.</summary>
    [HttpPost("{id:guid}/finish")]
    [ProducesResponseType(typeof(MockInterviewReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MockInterviewReportDto>> Finish(
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        var result = await sender.Send(new FinishMockInterviewCommand(id), ct);
        return Ok(result);
    }

    /// <summary>Get the persisted evaluation report for a finished mock interview session.</summary>
    [HttpGet("{id:guid}/report")]
    [ProducesResponseType(typeof(MockInterviewReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MockInterviewReportDto>> GetReport(
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetMockInterviewReportQuery(id), ct);
        return Ok(result);
    }

    /// <summary>Get the authenticated developer's mock interview history.</summary>
    [HttpGet("history")]
    [ProducesResponseType(typeof(List<MockInterviewHistoryItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<MockInterviewHistoryItemDto>>> GetHistory(CancellationToken ct)
    {
        var result = await sender.Send(new GetMockInterviewHistoryQuery(), ct);
        return Ok(result);
    }
}

public record StartMockInterviewRequest(int? TrackId = null, string? TargetRole = null, string DifficultyLevel = "Junior");
public record SendInterviewMessageRequest(string Message);
