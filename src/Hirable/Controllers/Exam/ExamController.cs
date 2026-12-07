using Hirable.Application.Exams.Commands;
using Hirable.Application.Exams.Dtos;
using Hirable.Application.Exams.Queries;
using Hirable.Core.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hirable.Controllers.Exam;

/// <summary>
/// Endpoints for discovering and administering skill verification exams and question banks.
/// </summary>
[ApiController]
[Route("api/exams")]
[Produces("application/json")]
public sealed class ExamController(ISender sender) : ControllerBase
{
    // ── Public Exam Discovery Endpoints ───────────────────────────────────────

    /// <summary>List available exams, optionally filtered by skill ID.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<ExamDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ExamDto>>> GetAll(
        [FromQuery] int? skillId,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default)
    {
        var allowInactive = includeInactive && User.IsInRole("Admin");
        var result = await sender.Send(new GetExamBySkillQuery(skillId, allowInactive), ct);
        return Ok(result);
    }

    /// <summary>Get detailed exam information including question bank (Admin only).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ExamDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamDetailDto>> GetById([FromRoute] Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetExamDetailQuery(id), ct);
        return Ok(result);
    }

    // ── Admin Exam Management ─────────────────────────────────────────────────

    /// <summary>Create a new skill exam (Admin only).</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ExamDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamDto>> Create(
        [FromBody] CreateExamCommand command,
        CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>Update an existing exam definition (Admin only).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ExamDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExamDto>> Update(
        [FromRoute] Guid id,
        [FromBody] UpdateExamRequest request,
        CancellationToken ct)
    {
        var command = new UpdateExamCommand(
            id,
            request.Title,
            request.Description,
            request.DurationMinutes,
            request.PassingScorePercent,
            request.TotalQuestions,
            request.DifficultyLevel,
            request.IsActive);

        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    // ── Admin Question Bank Management ────────────────────────────────────────

    /// <summary>Add a question to an exam question bank (Admin only).</summary>
    [HttpPost("{id:guid}/questions")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(QuestionAdminDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuestionAdminDto>> AddQuestion(
        [FromRoute] Guid id,
        [FromBody] AddQuestionRequest request,
        CancellationToken ct)
    {
        var command = new CreateQuestionCommand(
            id,
            request.QuestionText,
            request.QuestionType,
            request.Options,
            request.CorrectAnswer,
            request.Points,
            request.SortOrder,
            request.Explanation);

        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    /// <summary>Update an existing question (Admin only).</summary>
    [HttpPut("questions/{questionId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(QuestionAdminDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuestionAdminDto>> UpdateQuestion(
        [FromRoute] Guid questionId,
        [FromBody] UpdateQuestionRequest request,
        CancellationToken ct)
    {
        var command = new UpdateQuestionCommand(
            questionId,
            request.QuestionText,
            request.QuestionType,
            request.Options,
            request.CorrectAnswer,
            request.Points,
            request.SortOrder,
            request.Explanation,
            request.IsActive);

        var result = await sender.Send(command, ct);
        return Ok(result);
    }

    /// <summary>Delete or deactivate a question (Admin only).</summary>
    [HttpDelete("questions/{questionId:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteQuestion([FromRoute] Guid questionId, CancellationToken ct)
    {
        await sender.Send(new DeleteQuestionCommand(questionId), ct);
        return NoContent();
    }
}

public record UpdateExamRequest(
    string Title,
    string? Description,
    int DurationMinutes,
    int PassingScorePercent,
    int TotalQuestions,
    string DifficultyLevel,
    bool IsActive = true);

public record AddQuestionRequest(
    string QuestionText,
    QuestionType QuestionType,
    List<string>? Options,
    string CorrectAnswer,
    int Points = 10,
    int SortOrder = 0,
    string? Explanation = null);

public record UpdateQuestionRequest(
    string QuestionText,
    QuestionType QuestionType,
    List<string>? Options,
    string? CorrectAnswer = null,
    int Points = 10,
    int SortOrder = 0,
    string? Explanation = null,
    bool IsActive = true);
