using Hirable.Core.Entities.Catalog;
using Hirable.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hirable.EF.Seed;

/// <summary>
/// Idempotent seeder ensuring all five V1 roadmap.sh-inspired tracks
/// (Backend, Full-Stack, Software Architect, AI Engineer, Project Manager)
/// exist with skill categories, skills, curriculum steps, and curated resources.
/// </summary>
public static class V1TracksSeeder
{
    public static async Task SeedV1TracksAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await SeedAsync(db);
    }

    public static async Task SeedAsync(ApplicationDbContext db, CancellationToken ct = default)
    {
        // ── 1. Ensure Categories ──────────────────────────────────────────────
        var fundCat = await EnsureCategoryAsync(db, "Fundamentals", "code", 0, ct);
        var backendCat = await EnsureCategoryAsync(db, "Backend Development", "server", 1, ct);
        var frontendCat = await EnsureCategoryAsync(db, "Frontend Development", "layout", 2, ct);
        var archCat = await EnsureCategoryAsync(db, "Architecture & System Design", "cpu", 5, ct);
        var aiCat = await EnsureCategoryAsync(db, "AI & Machine Learning", "sparkles", 6, ct);
        var pmCat = await EnsureCategoryAsync(db, "Product & Project Management", "briefcase", 7, ct);

        // ── 2. Ensure Skills ──────────────────────────────────────────────────
        var git = await EnsureSkillAsync(db, fundCat.Id, "Git & Version Control", "git", 1,
            "Distributed version control, branching, merging, and pull request workflows.", ct);
        var csharp = await EnsureSkillAsync(db, backendCat.Id, "C#", "csharp", 2,
            "Modern C#, OOP, LINQ, and asynchronous programming.", ct);
        var aspnet = await EnsureSkillAsync(db, backendCat.Id, "ASP.NET Core", "aspnet-core", 3,
            "Web APIs, middleware, dependency injection, and EF Core.", ct);
        var sql = await EnsureSkillAsync(db, backendCat.Id, "SQL Server & Relational DBs", "sql-server", 2,
            "Relational modeling, indexing, transactions, and query optimization.", ct);
        var rest = await EnsureSkillAsync(db, backendCat.Id, "REST API Architecture", "rest-api", 2,
            "HTTP semantics, resource modeling, and API versioning.", ct);
        var ts = await EnsureSkillAsync(db, frontendCat.Id, "TypeScript", "typescript", 2,
            "Static typing, generics, and type-safe frontend engineering.", ct);
        var react = await EnsureSkillAsync(db, frontendCat.Id, "React", "react", 2,
            "Components, hooks, state management, and UI architecture.", ct);

        // Architecture skills
        var cleanArch = await EnsureSkillAsync(db, archCat.Id, "Clean & Modular Architecture", "clean-architecture", 3,
            "SOLID, DDD boundaries, modular monoliths, and dependency inversion.", ct);
        var sysDesign = await EnsureSkillAsync(db, archCat.Id, "System Design & Scalability", "system-design", 4,
            "Load balancing, caching strategies, sharding, and reliability patterns.", ct);
        var distributed = await EnsureSkillAsync(db, archCat.Id, "Distributed Systems & Messaging", "distributed-systems", 4,
            "Event-driven architecture, queues, idempotency, and eventual consistency.", ct);

        // AI Engineer skills
        var python = await EnsureSkillAsync(db, aiCat.Id, "Python for AI", "python-ai", 2,
            "Python fundamentals, async HTTP clients, data structures, and tooling.", ct);
        var llmEng = await EnsureSkillAsync(db, aiCat.Id, "LLM & Prompt Engineering", "llm-engineering", 3,
            "Structured outputs, function calling, context management, and evaluation.", ct);
        var ragAgents = await EnsureSkillAsync(db, aiCat.Id, "RAG & AI Agents", "rag-agents", 4,
            "Embeddings, vector search, retrieval pipelines, and agentic workflows.", ct);

        // Project Manager skills
        var agile = await EnsureSkillAsync(db, pmCat.Id, "Agile & Scrum Execution", "agile-scrum", 2,
            "Sprint planning, backlog refinement, velocity, and retrospectives.", ct);
        var roadmapping = await EnsureSkillAsync(db, pmCat.Id, "Product & Project Roadmapping", "project-roadmapping", 3,
            "Scope definition, milestone planning, prioritization frameworks, and KPIs.", ct);
        var riskStakeholders = await EnsureSkillAsync(db, pmCat.Id, "Risk & Stakeholder Management", "risk-stakeholders", 3,
            "Risk matrices, dependency tracking, trade-off communication, and delivery.", ct);

        // ── 3. Ensure 5 V1 Tracks + Steps + Curated Resources ─────────────────
        await EnsureTrackWithStepsAsync(db, "Backend Developer", "backend-developer",
            "Master server-side programming, relational databases, REST APIs, and scalable backend architecture.",
            "server",
            [
                (git, 1, true, "Pro Git Book", "https://git-scm.com/book/en/v2", ResourceType.Docs),
                (csharp, 2, true, "Microsoft C# Docs", "https://learn.microsoft.com/dotnet/csharp/", ResourceType.Docs),
                (sql, 3, true, "SQL Indexing & Tuning Guide", "https://use-the-index-luke.com/", ResourceType.Article),
                (rest, 4, true, "roadmap.sh Backend Guide", "https://roadmap.sh/backend", ResourceType.Docs),
                (aspnet, 5, true, "ASP.NET Core Official Docs", "https://learn.microsoft.com/aspnet/core/", ResourceType.Docs)
            ], ct);

        await EnsureTrackWithStepsAsync(db, "Full-Stack Developer", "fullstack-developer",
            "End-to-end web engineering from TypeScript and React UIs to APIs and relational databases.",
            "layers",
            [
                (git, 1, true, "Git Branching Interactive", "https://learngitbranching.js.org/", ResourceType.Course),
                (ts, 2, true, "TypeScript Handbook", "https://www.typescriptlang.org/docs/handbook/intro.html", ResourceType.Docs),
                (react, 3, true, "React Official Docs", "https://react.dev/learn", ResourceType.Docs),
                (rest, 4, true, "roadmap.sh Full-Stack Guide", "https://roadmap.sh/full-stack", ResourceType.Docs),
                (aspnet, 5, true, "ASP.NET Core Web APIs", "https://learn.microsoft.com/aspnet/core/web-api/", ResourceType.Docs)
            ], ct);

        await EnsureTrackWithStepsAsync(db, "Software Architect", "software-architect",
            "Design maintainable, scalable systems using clean architecture, system design, and distributed patterns.",
            "cpu",
            [
                (cleanArch, 1, true, "Microsoft .NET Architecture Guides", "https://learn.microsoft.com/dotnet/architecture/", ResourceType.Docs),
                (sysDesign, 2, true, "System Design Primer", "https://github.com/donnemartin/system-design-primer", ResourceType.Docs),
                (distributed, 3, true, "roadmap.sh Software Architect", "https://roadmap.sh/software-architect", ResourceType.Docs)
            ], ct);

        await EnsureTrackWithStepsAsync(db, "AI Engineer", "ai-engineer",
            "Build production AI applications with Python, LLM structured outputs, RAG pipelines, and agents.",
            "sparkles",
            [
                (python, 1, true, "Official Python Tutorial", "https://docs.python.org/3/tutorial/", ResourceType.Docs),
                (llmEng, 2, true, "Gemini API Documentation", "https://ai.google.dev/gemini-api/docs", ResourceType.Docs),
                (ragAgents, 3, true, "roadmap.sh AI Engineer", "https://roadmap.sh/ai-engineer", ResourceType.Docs)
            ], ct);

        await EnsureTrackWithStepsAsync(db, "Project Manager", "project-manager",
            "Lead software delivery with Agile execution, clear roadmapping, and proactive risk management.",
            "briefcase",
            [
                (agile, 1, true, "The Scrum Guide", "https://scrumguides.org/scrum-guide.html", ResourceType.Docs),
                (roadmapping, 2, true, "roadmap.sh Product/Project Guides", "https://roadmap.sh/product-manager", ResourceType.Docs),
                (riskStakeholders, 3, true, "PMI Risk Management Basics", "https://www.pmi.org/learning/library", ResourceType.Article)
            ], ct);
    }

    private static async Task<SkillCategory> EnsureCategoryAsync(
        ApplicationDbContext db, string name, string iconUrl, int sortOrder, CancellationToken ct)
    {
        var existing = await db.SkillCategories.FirstOrDefaultAsync(c => c.Name == name, ct);
        if (existing is not null) return existing;

        var category = new SkillCategory { Name = name, IconUrl = iconUrl, SortOrder = sortOrder };
        db.SkillCategories.Add(category);
        await db.SaveChangesAsync(ct);
        return category;
    }

    private static async Task<Skill> EnsureSkillAsync(
        ApplicationDbContext db, int categoryId, string name, string slug, int difficultyTier, string description, CancellationToken ct)
    {
        var existing = await db.Skills.FirstOrDefaultAsync(s => s.Slug == slug, ct);
        if (existing is not null) return existing;

        var skill = new Skill
        {
            CategoryId = categoryId,
            Name = name,
            Slug = slug,
            DifficultyTier = difficultyTier,
            Description = description
        };
        db.Skills.Add(skill);
        await db.SaveChangesAsync(ct);
        return skill;
    }

    private static async Task EnsureTrackWithStepsAsync(
        ApplicationDbContext db,
        string name,
        string slug,
        string description,
        string iconUrl,
        IReadOnlyList<(Skill Skill, int StageOrder, bool IsMandatory, string ResourceTitle, string ResourceUrl, ResourceType ResourceType)> steps,
        CancellationToken ct)
    {
        var track = await db.LearningTracks.FirstOrDefaultAsync(t => t.Slug == slug, ct);
        if (track is null)
        {
            track = new LearningTrack
            {
                Name = name,
                Slug = slug,
                Description = description,
                IconUrl = iconUrl,
                IsActive = true
            };
            db.LearningTracks.Add(track);
            await db.SaveChangesAsync(ct);
        }

        foreach (var step in steps)
        {
            var trackSkill = await db.TrackSkills
                .FirstOrDefaultAsync(ts => ts.TrackId == track.Id && ts.SkillId == step.Skill.Id, ct);

            if (trackSkill is null)
            {
                trackSkill = new TrackSkill
                {
                    TrackId = track.Id,
                    SkillId = step.Skill.Id,
                    StageOrder = step.StageOrder,
                    IsMandatory = step.IsMandatory
                };
                db.TrackSkills.Add(trackSkill);
                await db.SaveChangesAsync(ct);
            }

            var hasResource = await db.RoadmapResources
                .AnyAsync(r => r.TrackSkillId == trackSkill.Id && r.Url == step.ResourceUrl, ct);

            if (!hasResource)
            {
                db.RoadmapResources.Add(new RoadmapResource
                {
                    TrackSkillId = trackSkill.Id,
                    Title = step.ResourceTitle,
                    Url = step.ResourceUrl,
                    ResourceType = step.ResourceType,
                    SortOrder = 1
                });
                await db.SaveChangesAsync(ct);
            }
        }
    }
}
