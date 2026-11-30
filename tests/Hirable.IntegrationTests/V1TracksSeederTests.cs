using Hirable.EF;
using Hirable.EF.Seed;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hirable.IntegrationTests;

public class V1TracksSeederTests
{
    private static ApplicationDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task SeedAsync_CreatesAllFiveV1Tracks_AndIsIdempotent()
    {
        await using var db = CreateDbContext(nameof(SeedAsync_CreatesAllFiveV1Tracks_AndIsIdempotent));

        await V1TracksSeeder.SeedAsync(db);

        var expectedSlugs = new[]
        {
            "backend-developer",
            "fullstack-developer",
            "software-architect",
            "ai-engineer",
            "project-manager"
        };

        var tracks = await db.LearningTracks.Include(t => t.TrackSkills).ToListAsync();
        foreach (var slug in expectedSlugs)
        {
            var track = tracks.FirstOrDefault(t => t.Slug == slug && t.IsActive);
            Assert.NotNull(track);
            Assert.True(track.TrackSkills.Count >= 5, $"Expected >= 5 roadmap steps for {slug}");
        }

        var trackCountAfterFirst = await db.LearningTracks.CountAsync();
        var stepCountAfterFirst = await db.TrackSkills.CountAsync();
        var resourceCountAfterFirst = await db.RoadmapResources.CountAsync();

        // Run again to verify idempotency
        await V1TracksSeeder.SeedAsync(db);

        Assert.Equal(trackCountAfterFirst, await db.LearningTracks.CountAsync());
        Assert.Equal(stepCountAfterFirst, await db.TrackSkills.CountAsync());
        Assert.Equal(resourceCountAfterFirst, await db.RoadmapResources.CountAsync());
    }
}
