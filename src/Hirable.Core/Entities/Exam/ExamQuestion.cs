using Hirable.Core.Enums;

namespace Hirable.Core.Entities.Exam;

/// <summary>
/// Individual question in an exam. Supports MCQ, code challenges, and fill-in-the-blank.
/// </summary>
public class ExamQuestion
{
    public Guid Id { get; set; }
    public Guid ExamId { get; set; }

    public string QuestionText { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; }

    /// <summary>JSON array of answer options (for MCQ). Null for open-ended types.</summary>
    public string? OptionsJson { get; set; }

    /// <summary>SHA-256 hash of the correct answer — never stored in plaintext.</summary>
    public string CorrectAnswerHash { get; set; } = string.Empty;

    public int Points { get; set; }

    /// <summary>Display order within the exam.</summary>
    public int SortOrder { get; set; }

    public string? Explanation { get; set; }
    public bool IsActive { get; set; } = true;

    // ── Navigation properties ─────────────────────────────────────────────────
    public Exam Exam { get; set; } = null!;
    public ICollection<ExamAnswer> Answers { get; set; } = [];
}
