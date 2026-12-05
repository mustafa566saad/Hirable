using Hirable.Core.Entities.Catalog;
using Hirable.Core.Entities.Company;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Entities.Exam;
using Hirable.Core.Entities.Messaging;
using Hirable.Core.Entities.MockInterview;
using Hirable.Core.Entities.System;
using Microsoft.EntityFrameworkCore;

namespace Hirable.Application.Common.Interfaces;

/// <summary>
/// Application-layer abstraction over EF Core's DbContext.
/// Prevents Application from taking a direct dependency on Hirable.EF.
/// </summary>
public interface IApplicationDbContext
{
    // ── Identity & Profile ────────────────────────────────────────────────────
    DbSet<DeveloperProfile> DeveloperProfiles { get; }
    DbSet<CompanyProfile> CompanyProfiles { get; }

    // ── Skills Catalog ────────────────────────────────────────────────────────
    DbSet<SkillCategory> SkillCategories { get; }
    DbSet<Skill> Skills { get; }

    // ── Learning Tracks & Roadmaps ────────────────────────────────────────────
    DbSet<LearningTrack> LearningTracks { get; }
    DbSet<TrackSkill> TrackSkills { get; }
    DbSet<DeveloperTrackEnrollment> DeveloperTrackEnrollments { get; }
    DbSet<RoadmapStep> RoadmapSteps { get; }
    DbSet<RoadmapResource> RoadmapResources { get; }

    // ── Developer Skills ──────────────────────────────────────────────────────
    DbSet<DeveloperSkill> DeveloperSkills { get; }

    // ── Exam Engine ───────────────────────────────────────────────────────────
    DbSet<Exam> Exams { get; }
    DbSet<ExamQuestion> ExamQuestions { get; }
    DbSet<ExamSession> ExamSessions { get; }
    DbSet<ExamAnswer> ExamAnswers { get; }
    DbSet<AntiCheatLog> AntiCheatLogs { get; }

    // ── AI Mock Interviews ────────────────────────────────────────────────────
    DbSet<MockInterviewSession> MockInterviewSessions { get; }
    DbSet<MockInterviewMessage> MockInterviewMessages { get; }
    DbSet<MockInterviewReport> MockInterviewReports { get; }

    // ── B2B Monetization ──────────────────────────────────────────────────────
    DbSet<CreditPackage> CreditPackages { get; }
    DbSet<CreditTransaction> CreditTransactions { get; }
    DbSet<CandidateUnlock> CandidateUnlocks { get; }

    // ── Messaging ─────────────────────────────────────────────────────────────
    DbSet<Conversation> Conversations { get; }
    DbSet<Message> Messages { get; }

    // ── System ────────────────────────────────────────────────────────────────
    DbSet<Notification> Notifications { get; }
    DbSet<AdminAuditLog> AdminAuditLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes an operation inside a Serializable database transaction when backed by a relational
    /// provider (skipped transparently on EF InMemory), closing check-then-act concurrency races.
    /// </summary>
    Task<T> ExecuteInSerializableTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken = default);
}
