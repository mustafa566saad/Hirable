using Hirable.Application.Common.Interfaces;
using Hirable.Core.Entities.Catalog;
using Hirable.Core.Entities.Company;
using Hirable.Core.Entities.Developer;
using ExamEntity = Hirable.Core.Entities.Exam.Exam;
using Hirable.Core.Entities.Exam;
using Hirable.Core.Entities.Identity;
using Hirable.Core.Entities.Messaging;
using Hirable.Core.Entities.MockInterview;
using Hirable.Core.Entities.System;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Hirable.EF;

/// <summary>
/// Central EF Core DbContext.
/// Inherits from IdentityDbContext so ASP.NET Identity tables are managed here.
/// </summary>
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options), IApplicationDbContext
{
    // ── Identity & Profile ────────────────────────────────────────────────────
    public DbSet<DeveloperProfile> DeveloperProfiles => Set<DeveloperProfile>();
    public DbSet<CompanyProfile> CompanyProfiles => Set<CompanyProfile>();

    // ── Skills Catalog ────────────────────────────────────────────────────────
    public DbSet<SkillCategory> SkillCategories => Set<SkillCategory>();
    public DbSet<Skill> Skills => Set<Skill>();

    // ── Learning Tracks & Roadmaps ────────────────────────────────────────────
    public DbSet<LearningTrack> LearningTracks => Set<LearningTrack>();
    public DbSet<TrackSkill> TrackSkills => Set<TrackSkill>();
    public DbSet<DeveloperTrackEnrollment> DeveloperTrackEnrollments => Set<DeveloperTrackEnrollment>();
    public DbSet<RoadmapStep> RoadmapSteps => Set<RoadmapStep>();
    public DbSet<RoadmapResource> RoadmapResources => Set<RoadmapResource>();

    // ── Developer Skills ──────────────────────────────────────────────────────
    public DbSet<DeveloperSkill> DeveloperSkills => Set<DeveloperSkill>();

    // ── Exam Engine ───────────────────────────────────────────────────────────
    public DbSet<ExamEntity> Exams => Set<ExamEntity>();
    public DbSet<ExamQuestion> ExamQuestions => Set<ExamQuestion>();
    public DbSet<ExamSession> ExamSessions => Set<ExamSession>();
    public DbSet<ExamAnswer> ExamAnswers => Set<ExamAnswer>();
    public DbSet<AntiCheatLog> AntiCheatLogs => Set<AntiCheatLog>();

    // ── AI Mock Interviews ────────────────────────────────────────────────────
    public DbSet<MockInterviewSession> MockInterviewSessions => Set<MockInterviewSession>();
    public DbSet<MockInterviewMessage> MockInterviewMessages => Set<MockInterviewMessage>();
    public DbSet<MockInterviewReport> MockInterviewReports => Set<MockInterviewReport>();

    // ── B2B Monetization ──────────────────────────────────────────────────────
    public DbSet<CreditPackage> CreditPackages => Set<CreditPackage>();
    public DbSet<CreditTransaction> CreditTransactions => Set<CreditTransaction>();
    public DbSet<CandidateUnlock> CandidateUnlocks => Set<CandidateUnlock>();

    // ── Messaging ─────────────────────────────────────────────────────────────
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();

    // ── System ────────────────────────────────────────────────────────────────
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();

    public async Task<T> ExecuteInSerializableTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        if (!Database.IsRelational())
            return await action(cancellationToken);

        await using var transaction = await Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);
        var result = await action(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Apply all IEntityTypeConfiguration<T> classes found in this assembly
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // ── Unique constraints ────────────────────────────────────────────────

        builder.Entity<DeveloperProfile>(e =>
        {
            e.HasIndex(d => d.UserId).IsUnique();
            e.HasIndex(d => d.CandidateNumber).IsUnique();
        });

        builder.Entity<CompanyProfile>(e =>
        {
            e.HasIndex(c => c.UserId).IsUnique();
        });

        builder.Entity<Skill>(e =>
        {
            e.HasIndex(s => s.Slug).IsUnique();
        });

        builder.Entity<LearningTrack>(e =>
        {
            e.HasIndex(t => t.Slug).IsUnique();
        });

        builder.Entity<DeveloperSkill>(e =>
        {
            // A developer can only claim a skill once
            e.HasIndex(ds => new { ds.DeveloperProfileId, ds.SkillId }).IsUnique();
        });

        builder.Entity<CandidateUnlock>(e =>
        {
            // A company can only unlock a developer once
            e.HasIndex(cu => new { cu.CompanyProfileId, cu.DeveloperProfileId }).IsUnique();
        });

        // ── Performance indexes ───────────────────────────────────────────────

        builder.Entity<DeveloperSkill>(e =>
        {
            e.HasIndex(ds => new { ds.SkillId, ds.VerificationStatus });
        });

        builder.Entity<ExamSession>(e =>
        {
            e.HasIndex(es => new { es.DeveloperProfileId, es.ExamId, es.Status });
        });

        builder.Entity<AntiCheatLog>(e =>
        {
            e.HasIndex(a => new { a.ExamSessionId, a.OccurredAt });
        });

        builder.Entity<CompanyProfile>(e =>
        {
            e.HasIndex(c => c.KycStatus);
        });

        builder.Entity<Notification>(e =>
        {
            e.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });
        });

        // ── Relationships ─────────────────────────────────────────────────────

        // DeveloperProfile → ApplicationUser (1:1)
        builder.Entity<DeveloperProfile>(e =>
        {
            e.HasOne(d => d.User)
             .WithOne(u => u.DeveloperProfile)
             .HasForeignKey<DeveloperProfile>(d => d.UserId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // CompanyProfile → ApplicationUser (1:1)
        builder.Entity<CompanyProfile>(e =>
        {
            e.HasOne(c => c.User)
             .WithOne(u => u.CompanyProfile)
             .HasForeignKey<CompanyProfile>(c => c.UserId)
             .OnDelete(DeleteBehavior.Restrict);

            // Self-reference: which admin approved the KYC
            e.HasOne(c => c.ApprovedByAdmin)
             .WithMany()
             .HasForeignKey(c => c.ApprovedByAdminId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // DeveloperSkill → VerifiedByExamSession (optional FK, no cascade)
        builder.Entity<DeveloperSkill>(e =>
        {
            e.HasOne(ds => ds.VerifiedByExamSession)
             .WithMany()
             .HasForeignKey(ds => ds.VerifiedByExamSessionId)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(ds => ds.DeveloperProfile)
             .WithMany(dp => dp.Skills)
             .HasForeignKey(ds => ds.DeveloperProfileId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(ds => ds.Skill)
             .WithMany(s => s.DeveloperSkills)
             .HasForeignKey(ds => ds.SkillId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ExamSession → DeveloperProfile / Exam (no cascade on both to avoid multiple paths)
        builder.Entity<ExamSession>(e =>
        {
            e.HasIndex(es => new { es.DeveloperProfileId, es.ExamId })
             .IsUnique()
             .HasDatabaseName("IX_ExamSessions_DeveloperProfileId_ExamId_Active")
             .HasFilter("[Status] IN ('Started', 'InProgress')");

            e.HasOne(es => es.DeveloperProfile)
             .WithMany(dp => dp.ExamSessions)
             .HasForeignKey(es => es.DeveloperProfileId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne<ExamEntity>(es => es.Exam)
             .WithMany(ex => ex.Sessions)
             .HasForeignKey(es => es.ExamId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ExamAnswer → ExamSession / ExamQuestion
        builder.Entity<ExamAnswer>(e =>
        {
            e.Property(ea => ea.SubmittedAnswer).HasMaxLength(10_000);

            e.HasOne(ea => ea.ExamSession)
             .WithMany(es => es.Answers)
             .HasForeignKey(ea => ea.ExamSessionId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(ea => ea.Question)
             .WithMany(q => q.Answers)
             .HasForeignKey(ea => ea.QuestionId)
             .OnDelete(DeleteBehavior.Restrict);

            // Prevent duplicate answers from browser retries / concurrent submissions
            e.HasIndex(ea => new { ea.ExamSessionId, ea.QuestionId }).IsUnique();
        });

        // AntiCheatLog — append-only; bigint PK uses HiLo or identity
        builder.Entity<AntiCheatLog>(e =>
        {
            e.HasOne(a => a.ExamSession)
             .WithMany(es => es.AntiCheatLogs)
             .HasForeignKey(a => a.ExamSessionId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // RoadmapStep → ExamSession (optional)
        builder.Entity<RoadmapStep>(e =>
        {
            e.HasOne(rs => rs.ExamSession)
             .WithMany()
             .HasForeignKey(rs => rs.ExamSessionId)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(rs => rs.Enrollment)
             .WithMany(en => en.RoadmapSteps)
             .HasForeignKey(rs => rs.EnrollmentId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(rs => rs.TrackSkill)
             .WithMany(ts => ts.RoadmapSteps)
             .HasForeignKey(rs => rs.TrackSkillId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // CreditTransaction → CandidateUnlock (optional FK)
        builder.Entity<CreditTransaction>(e =>
        {
            e.HasOne(ct => ct.RelatedUnlock)
             .WithMany()
             .HasForeignKey(ct => ct.RelatedUnlockId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // CandidateUnlock — no cascade from both sides to avoid multiple-cascade paths
        builder.Entity<CandidateUnlock>(e =>
        {
            e.HasOne(cu => cu.CompanyProfile)
             .WithMany(cp => cp.CandidateUnlocks)
             .HasForeignKey(cu => cu.CompanyProfileId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(cu => cu.DeveloperProfile)
             .WithMany(dp => dp.CandidateUnlocks)
             .HasForeignKey(cu => cu.DeveloperProfileId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // Conversation — no cascade from both sides
        builder.Entity<Conversation>(e =>
        {
            e.HasOne(c => c.CompanyProfile)
             .WithMany(cp => cp.Conversations)
             .HasForeignKey(c => c.CompanyProfileId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(c => c.DeveloperProfile)
             .WithMany(dp => dp.Conversations)
             .HasForeignKey(c => c.DeveloperProfileId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // Message → ApplicationUser (sender)
        builder.Entity<Message>(e =>
        {
            e.HasOne(m => m.Sender)
             .WithMany()
             .HasForeignKey(m => m.SenderUserId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // Notification → ApplicationUser
        builder.Entity<Notification>(e =>
        {
            e.HasOne(n => n.User)
             .WithMany(u => u.Notifications)
             .HasForeignKey(n => n.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // AdminAuditLog → ApplicationUser
        builder.Entity<AdminAuditLog>(e =>
        {
            e.HasOne(a => a.AdminUser)
             .WithMany(u => u.AdminAuditLogs)
             .HasForeignKey(a => a.AdminUserId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Column precision ──────────────────────────────────────────────────

        builder.Entity<CreditPackage>(e =>
        {
            e.Property(p => p.PriceUsd).HasPrecision(18, 2);
        });

        // ── Enum conversions (stored as strings in DB) ────────────────────────

        builder.Entity<DeveloperSkill>()
            .Property(ds => ds.VerificationStatus)
            .HasConversion<string>();

        builder.Entity<CompanyProfile>()
            .Property(cp => cp.KycStatus)
            .HasConversion<string>();

        builder.Entity<ExamSession>()
            .Property(es => es.Status)
            .HasConversion<string>();

        builder.Entity<AntiCheatLog>()
            .Property(a => a.EventType)
            .HasConversion<string>();

        builder.Entity<AntiCheatLog>()
            .Property(a => a.Severity)
            .HasConversion<string>();

        builder.Entity<ExamQuestion>()
            .Property(q => q.QuestionType)
            .HasConversion<string>();

        builder.Entity<RoadmapStep>()
            .Property(rs => rs.Status)
            .HasConversion<string>();

        builder.Entity<DeveloperTrackEnrollment>()
            .Property(en => en.Status)
            .HasConversion<string>();

        builder.Entity<CreditTransaction>()
            .Property(ct => ct.TransactionType)
            .HasConversion<string>();

        builder.Entity<Notification>()
            .Property(n => n.Type)
            .HasConversion<string>();

        builder.Entity<RoadmapResource>()
            .Property(r => r.ResourceType)
            .HasConversion<string>();

        // ── AI Mock Interviews ────────────────────────────────────────────────

        builder.Entity<MockInterviewSession>(e =>
        {
            e.HasIndex(s => new { s.DeveloperProfileId, s.StartedAt });

            e.HasOne(s => s.DeveloperProfile)
             .WithMany()
             .HasForeignKey(s => s.DeveloperProfileId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(s => s.Track)
             .WithMany()
             .HasForeignKey(s => s.TrackId)
             .OnDelete(DeleteBehavior.SetNull);

            e.Property(s => s.Status).HasConversion<string>().IsConcurrencyToken();
            e.Property(s => s.TurnCount).IsConcurrencyToken();
            e.Property(s => s.TargetRole).HasMaxLength(150);
            e.Property(s => s.DifficultyLevel).HasMaxLength(50);
        });

        builder.Entity<MockInterviewMessage>(e =>
        {
            e.HasIndex(m => new { m.SessionId, m.TurnNumber, m.Role }).IsUnique();

            e.HasOne(m => m.Session)
             .WithMany(s => s.Messages)
             .HasForeignKey(m => m.SessionId)
             .OnDelete(DeleteBehavior.Cascade);

            e.Property(m => m.Role).HasConversion<string>();
        });

        builder.Entity<MockInterviewReport>(e =>
        {
            e.HasIndex(r => r.SessionId).IsUnique();

            e.HasOne(r => r.Session)
             .WithOne(s => s.Report)
             .HasForeignKey<MockInterviewReport>(r => r.SessionId)
             .OnDelete(DeleteBehavior.Cascade);

            e.Property(r => r.ReadinessLevel).HasMaxLength(100);
        });
    }
}
