namespace Hirable.Application.Exams.Dtos;

/// <summary>
/// General exam overview for catalog/skill views.
/// </summary>
public record ExamDto(
    Guid Id,
    int SkillId,
    string SkillName,
    string Title,
    string? Description,
    int DurationMinutes,
    int PassingScorePercent,
    int TotalQuestions,
    string DifficultyLevel,
    bool IsActive,
    int QuestionCount);

/// <summary>
/// Admin view of an exam including all questions and answers.
/// </summary>
public record ExamDetailDto(
    Guid Id,
    int SkillId,
    string SkillName,
    string Title,
    string? Description,
    int DurationMinutes,
    int PassingScorePercent,
    int TotalQuestions,
    string DifficultyLevel,
    bool IsActive,
    List<QuestionAdminDto> Questions);

/// <summary>
/// Admin representation of an exam question.
/// </summary>
public record QuestionAdminDto(
    Guid Id,
    Guid ExamId,
    string QuestionText,
    string QuestionType,
    List<string>? Options,
    int Points,
    int SortOrder,
    string? Explanation,
    bool IsActive);

/// <summary>
/// Student/developer view of an exam question during an active session (answers hidden).
/// </summary>
public record QuestionStudentDto(
    Guid Id,
    string QuestionText,
    string QuestionType,
    List<string>? Options,
    int Points,
    int SortOrder);

/// <summary>
/// Payload returned when an exam session begins.
/// </summary>
public record ExamSessionInitDto(
    Guid SessionId,
    Guid ExamId,
    string ExamTitle,
    string SkillName,
    int DurationMinutes,
    DateTimeOffset StartedAt,
    DateTimeOffset ExpiresAt,
    List<QuestionStudentDto> Questions);

/// <summary>
/// Result of an answer submission during an active exam.
/// </summary>
public record SubmitAnswerResponseDto(
    Guid AnswerId,
    Guid QuestionId,
    bool IsRecorded);

/// <summary>
/// Strengths, weaknesses, and next-step recommendations for an exam attempt.
/// </summary>
public record ExamFeedbackDto(
    List<string> Strengths,
    List<string> Weaknesses,
    List<string> Recommendations);

/// <summary>
/// Final graded result of a finished exam session.
/// </summary>
public record ExamResultDto(
    Guid SessionId,
    Guid ExamId,
    string ExamTitle,
    string SkillName,
    int ScorePercent,
    bool Passed,
    int PassingScorePercent,
    DateTimeOffset StartedAt,
    DateTimeOffset FinishedAt,
    int TotalQuestions,
    int CorrectAnswersCount,
    List<QuestionResultDto> Questions,
    ExamFeedbackDto? Feedback = null);

/// <summary>
/// Per-question review breakdown inside the final exam result.
/// </summary>
public record QuestionResultDto(
    Guid QuestionId,
    string QuestionText,
    string? SubmittedAnswer,
    bool IsCorrect,
    int PointsAwarded,
    int MaxPoints,
    string? Explanation);

/// <summary>
/// Summary item in developer's past exam history.
/// </summary>
public record DeveloperExamHistoryItemDto(
    Guid SessionId,
    Guid ExamId,
    string ExamTitle,
    string SkillName,
    int? ScorePercent,
    bool? Passed,
    string Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt);

/// <summary>
/// Per-skill session status inside a placement / skill-verification exam plan.
/// </summary>
public record PlacementSkillSessionDto(
    int SkillId,
    string SkillName,
    string Status,
    ExamSessionInitDto? Session,
    string? Message = null);

/// <summary>
/// Aggregated placement exam plan started for a developer's claimed skills.
/// </summary>
public record PlacementExamPlanDto(
    int TotalSelectedSkills,
    int SessionsStarted,
    List<PlacementSkillSessionDto> Items);
