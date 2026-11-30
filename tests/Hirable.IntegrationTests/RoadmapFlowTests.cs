using Hirable.Application.Common.Interfaces;
using Hirable.Application.Roadmaps.Commands;
using Hirable.Application.Roadmaps.Queries;
using Hirable.Core.Entities.Catalog;
using Hirable.Core.Entities.Developer;
using Hirable.Core.Enums;
using Hirable.EF;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hirable.IntegrationTests;

public class RoadmapFlowTests
{
    private static ApplicationDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new ApplicationDbContext(options);
    }

    private static async Task<(Guid UserId, int TrackId, int FirstTrackSkillId, int SecondTrackSkillId)> SeedTrackAsync(
        ApplicationDbContext db)
    {
        var userId = Guid.NewGuid();
        var profile = new DeveloperProfile
        {
            UserId = userId,
            FirstName = "Mustafa",
            LastName = "Dev"
        };
        db.DeveloperProfiles.Add(profile);

        var category = new SkillCategory { Name = "Backend", SortOrder = 1 };
        db.SkillCategories.Add(category);
        await db.SaveChangesAsync();

        var skill1 = new Skill { Name = "C#", Slug = "csharp", CategoryId = category.Id };
        var skill2 = new Skill { Name = "ASP.NET Core", Slug = "aspnet-core", CategoryId = category.Id };
        db.Skills.AddRange(skill1, skill2);
        await db.SaveChangesAsync();

        var track = new LearningTrack
        {
            Name = "Backend Developer",
            Slug = "backend-developer",
            Description = "Backend track",
            IsActive = true
        };
        db.LearningTracks.Add(track);
        await db.SaveChangesAsync();

        var ts1 = new TrackSkill { TrackId = track.Id, SkillId = skill1.Id, StageOrder = 1, IsMandatory = true };
        var ts2 = new TrackSkill { TrackId = track.Id, SkillId = skill2.Id, StageOrder = 2, IsMandatory = true };
        db.TrackSkills.AddRange(ts1, ts2);
        await db.SaveChangesAsync();

        db.RoadmapResources.Add(new RoadmapResource
        {
            TrackSkillId = ts1.Id,
            Title = "Official C# Docs",
            Url = "https://learn.microsoft.com/dotnet/csharp/",
            ResourceType = ResourceType.Docs,
            SortOrder = 1
        });
        await db.SaveChangesAsync();

        return (userId, track.Id, ts1.Id, ts2.Id);
    }

    [Fact]
    public async Task EnrollInTrack_CreatesOrderedSteps_AndIsIdempotentOnDuplicate()
    {
        await using var db = CreateDbContext(nameof(EnrollInTrack_CreatesOrderedSteps_AndIsIdempotentOnDuplicate));
        var (userId, trackId, _, _) = await SeedTrackAsync(db);
        var currentUser = new FakeCurrentUserService(userId);
        var handler = new EnrollInTrackCommandHandler(db, currentUser);

        var firstResult = await handler.Handle(new EnrollInTrackCommand(trackId), CancellationToken.None);
        var secondResult = await handler.Handle(new EnrollInTrackCommand(trackId), CancellationToken.None);

        Assert.Equal(firstResult.EnrollmentId, secondResult.EnrollmentId);
        Assert.Equal(1, await db.DeveloperTrackEnrollments.CountAsync());
        Assert.Equal(2, firstResult.Steps.Count);
        Assert.Equal("Available", firstResult.Steps[0].Status);
        Assert.Equal("Locked", firstResult.Steps[1].Status);
        Assert.Single(firstResult.Steps[0].Resources);
    }

    [Fact]
    public async Task CompleteStep_VerifiesSkill_UnlocksNextStep_AndUpdatesProgress()
    {
        await using var db = CreateDbContext(nameof(CompleteStep_VerifiesSkill_UnlocksNextStep_AndUpdatesProgress));
        var (userId, trackId, ts1Id, ts2Id) = await SeedTrackAsync(db);
        var currentUser = new FakeCurrentUserService(userId);

        var enrollHandler = new EnrollInTrackCommandHandler(db, currentUser);
        var enrollment = await enrollHandler.Handle(new EnrollInTrackCommand(trackId), CancellationToken.None);

        var completeHandler = new CompleteRoadmapStepCommandHandler(db, currentUser);
        var afterStep1 = await completeHandler.Handle(
            new CompleteRoadmapStepCommand(enrollment.EnrollmentId, ts1Id, ScorePercent: 90),
            CancellationToken.None);

        Assert.Equal(50, afterStep1.ProgressPercent);
        Assert.Equal("Verified", afterStep1.Steps[0].Status);
        Assert.Equal("Available", afterStep1.Steps[1].Status);

        var afterStep2 = await completeHandler.Handle(
            new CompleteRoadmapStepCommand(enrollment.EnrollmentId, ts2Id, ScorePercent: 85),
            CancellationToken.None);

        Assert.Equal(100, afterStep2.ProgressPercent);
        Assert.Equal("Completed", afterStep2.Status);

        var getHandler = new GetDeveloperRoadmapQueryHandler(db, currentUser);
        var fetched = await getHandler.Handle(new GetDeveloperRoadmapQuery(enrollment.EnrollmentId), CancellationToken.None);
        Assert.Equal(100, fetched.ProgressPercent);
        Assert.Equal(2, fetched.Steps.Count);
    }

    private sealed class FakeCurrentUserService(Guid userId) : ICurrentUserService
    {
        public Guid? UserId => userId;
        public string? Email => "dev@hirable.io";
        public bool EmailConfirmed => true;
        public IReadOnlyList<string> Roles => ["Developer"];
        public bool IsAuthenticated => true;
        public bool IsInRole(string role) => Roles.Contains(role);
    }
}
