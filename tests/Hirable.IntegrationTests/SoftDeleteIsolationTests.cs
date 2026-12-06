using Hirable.Application.Catalog.Queries;
using Hirable.Application.Common.Exceptions;
using Hirable.Application.Common.Interfaces;
using Hirable.Application.Exams.Queries;
using Hirable.Application.Tracks.Queries;
using Hirable.Core.Entities.Catalog;
using Hirable.Core.Entities.Exam;
using Hirable.EF;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hirable.IntegrationTests;

public class SoftDeleteIsolationTests
{
    private static ApplicationDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task<(Skill ActiveSkill, Skill InactiveSkill, LearningTrack ActiveTrack, LearningTrack InactiveTrack)> SeedCatalogAsync(
        ApplicationDbContext db)
    {
        var cat = new SkillCategory { Name = "Backend", SortOrder = 1 };
        db.SkillCategories.Add(cat);
        await db.SaveChangesAsync();

        var activeSkill = new Skill { Name = "C#", Slug = "csharp", CategoryId = cat.Id, IsActive = true };
        var inactiveSkill = new Skill { Name = "Legacy", Slug = "legacy", CategoryId = cat.Id, IsActive = false };
        db.Skills.AddRange(activeSkill, inactiveSkill);
        await db.SaveChangesAsync();

        var activeTrack = new LearningTrack { Name = "Backend", Slug = "backend", IsActive = true };
        var inactiveTrack = new LearningTrack { Name = "Retired", Slug = "retired", IsActive = false };
        db.LearningTracks.AddRange(activeTrack, inactiveTrack);
        await db.SaveChangesAsync();

        db.TrackSkills.AddRange(
            new TrackSkill { TrackId = activeTrack.Id, SkillId = activeSkill.Id, StageOrder = 1, IsMandatory = true },
            new TrackSkill { TrackId = activeTrack.Id, SkillId = inactiveSkill.Id, StageOrder = 2, IsMandatory = true });

        db.Exams.AddRange(
            new Exam { Id = Guid.NewGuid(), SkillId = activeSkill.Id, Title = "Active Exam", IsActive = true },
            new Exam { Id = Guid.NewGuid(), SkillId = activeSkill.Id, Title = "Inactive Exam", IsActive = false },
            new Exam { Id = Guid.NewGuid(), SkillId = inactiveSkill.Id, Title = "Exam Under Inactive Skill", IsActive = true });

        await db.SaveChangesAsync();
        return (activeSkill, inactiveSkill, activeTrack, inactiveTrack);
    }

    [Fact]
    public async Task AnonymousAndDeveloperCallers_CannotBypassSoftDeletes_ViaIncludeInactiveOrDirectLookup()
    {
        await using var db = CreateDbContext(nameof(AnonymousAndDeveloperCallers_CannotBypassSoftDeletes_ViaIncludeInactiveOrDirectLookup));
        var (activeSkill, inactiveSkill, activeTrack, inactiveTrack) = await SeedCatalogAsync(db);

        ICurrentUserService dev = new RoleUser("Developer");

        // List queries ignore includeInactive=true for non-Admin
        var skills = await new GetAllSkillsQueryHandler(db, dev).Handle(new GetAllSkillsQuery(IncludeInactive: true), CancellationToken.None);
        Assert.Single(skills);
        Assert.Equal(activeSkill.Id, skills[0].Id);

        var tracks = await new GetAllTracksQueryHandler(db, dev).Handle(new GetAllTracksQuery(IncludeInactive: true), CancellationToken.None);
        Assert.Single(tracks);
        Assert.Equal(activeTrack.Id, tracks[0].Id);

        var exams = await new GetExamBySkillQueryHandler(db, dev).Handle(new GetExamBySkillQuery(IncludeInactive: true), CancellationToken.None);
        Assert.Single(exams);
        Assert.Equal("Active Exam", exams[0].Title);

        // Direct ID/slug lookups reject inactive records and hide inactive skills inside active tracks
        await Assert.ThrowsAsync<NotFoundException>(
            () => new GetSkillByIdQueryHandler(db, dev).Handle(new GetSkillByIdQuery(inactiveSkill.Id), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(
            () => new GetSkillBySlugQueryHandler(db, dev).Handle(new GetSkillBySlugQuery(inactiveSkill.Slug), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(
            () => new GetTrackByIdQueryHandler(db, dev).Handle(new GetTrackByIdQuery(inactiveTrack.Id), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(
            () => new GetTrackBySlugQueryHandler(db, dev).Handle(new GetTrackBySlugQuery(inactiveTrack.Slug), CancellationToken.None));

        var trackById = await new GetTrackByIdQueryHandler(db, dev).Handle(new GetTrackByIdQuery(activeTrack.Id), CancellationToken.None);
        Assert.Single(trackById.Skills);
        Assert.Equal(activeSkill.Id, trackById.Skills[0].SkillId);

        var trackBySlug = await new GetTrackBySlugQueryHandler(db, dev).Handle(new GetTrackBySlugQuery(activeTrack.Slug), CancellationToken.None);
        Assert.Single(trackBySlug.Skills);
        Assert.Equal(activeSkill.Id, trackBySlug.Skills[0].SkillId);
    }

    [Fact]
    public async Task AdminCaller_CanInspectInactiveRecordsWhenRequested()
    {
        await using var db = CreateDbContext(nameof(AdminCaller_CanInspectInactiveRecordsWhenRequested));
        var (_, inactiveSkill, _, inactiveTrack) = await SeedCatalogAsync(db);

        ICurrentUserService admin = new RoleUser("Admin");

        var skills = await new GetAllSkillsQueryHandler(db, admin).Handle(new GetAllSkillsQuery(IncludeInactive: true), CancellationToken.None);
        Assert.Equal(2, skills.Count);

        var tracks = await new GetAllTracksQueryHandler(db, admin).Handle(new GetAllTracksQuery(IncludeInactive: true), CancellationToken.None);
        Assert.Equal(2, tracks.Count);

        var exams = await new GetExamBySkillQueryHandler(db, admin).Handle(new GetExamBySkillQuery(IncludeInactive: true), CancellationToken.None);
        Assert.Equal(3, exams.Count);

        var inactiveSkillDto = await new GetSkillByIdQueryHandler(db, admin).Handle(new GetSkillByIdQuery(inactiveSkill.Id), CancellationToken.None);
        Assert.False(inactiveSkillDto.IsActive);

        var inactiveTrackDto = await new GetTrackBySlugQueryHandler(db, admin).Handle(new GetTrackBySlugQuery(inactiveTrack.Slug), CancellationToken.None);
        Assert.False(inactiveTrackDto.IsActive);
    }

    private sealed class RoleUser(string role) : ICurrentUserService
    {
        public Guid? UserId => Guid.NewGuid();
        public string? Email => "user@hirable.io";
        public bool EmailConfirmed => true;
        public IReadOnlyList<string> Roles => [role];
        public bool IsAuthenticated => true;
        public bool IsInRole(string r) => Roles.Contains(r);
    }
}
