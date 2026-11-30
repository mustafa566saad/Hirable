using Hirable.Application.Exams.Commands;
using Hirable.Application.Exams.Dtos;
using Hirable.Application.Exams.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hirable.Controllers.Exam;

/// <summary>
/// Endpoints for starting, taking, and reviewing proctored and standard exam sessions.
/// </summary>
[ApiController]
[Route("api/exam-sessions")]
[Produces("application/json")]
public sealed class ExamSessionController(ISender sender) : ControllerBase
{
    /// <summary>Start a new exam session for the authenticated developer.</summary>
    [HttpPost]
    [Authorize(Roles = "Developer")]
    [ProducesResponseType(typeof(ExamSessionInitDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamSessionInitDto>> StartSession(
        [FromBody] StartExamSessionRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(new StartExamSessionCommand(request.ExamId), ct);
        return Ok(result);
    }

    /// <summary>Start a placement verification exam batch for selected claimed skills.</summary>
    [HttpPost("placement")]
    [Authorize(Roles = "Developer")]
    [ProducesResponseType(typeof(PlacementExamPlanDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PlacementExamPlanDto>> StartPlacement(
        [FromBody] StartPlacementExamRequest request,
        CancellationToken ct)
    {
        var result = await sender.Send(new StartPlacementExamCommand(request.SkillIds), ct);
        return Ok(result);
    }

    /// <summary>Submit an answer to a question during an active exam session.</summary>
    [HttpPost("{id:guid}/answers")]
    [Authorize(Roles = "Developer")]
    [ProducesResponseType(typeof(SubmitAnswerResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubmitAnswerResponseDto>> SubmitAnswer(
        [FromRoute] Guid id,
        [FromBody] SubmitAnswerRequest request,
        CancellationToken ct)
    {
        var command = new SubmitAnswerCommand(id, request.QuestionId, request.SubmittedAnswer);
        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    /// <summary>Finish the exam session, perform final grading, and verify skill if passed.</summary>
    [HttpPost("{id:guid}/finish")]
    [Authorize(Roles = "Developer")]
    [ProducesResponseType(typeof(ExamResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamResultDto>> Finish(
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        var result = await sender.Send(new FinishExamSessionCommand(id), ct);
        return Ok(result);
    }

    /// <summary>Get the final graded results and question review for an exam session.</summary>
    [HttpGet("{id:guid}/result")]
    [Authorize(Roles = "Developer,Admin")]
    [ProducesResponseType(typeof(ExamResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamResultDto>> GetResult(
        [FromRoute] Guid id,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetSessionResultQuery(id), ct);
        return Ok(result);
    }

    /// <summary>Get the authenticated developer's full exam attempt history.</summary>
    [HttpGet("history")]
    [Authorize(Roles = "Developer")]
    [ProducesResponseType(typeof(List<DeveloperExamHistoryItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<DeveloperExamHistoryItemDto>>> GetHistory(CancellationToken ct)
    {
        var result = await sender.Send(new GetDeveloperExamHistoryQuery(), ct);
        return Ok(result);
    }
}

public record StartExamSessionRequest(Guid ExamId);
public record StartPlacementExamRequest(List<int> SkillIds);
public record SubmitAnswerRequest(Guid QuestionId, string SubmittedAnswer);
