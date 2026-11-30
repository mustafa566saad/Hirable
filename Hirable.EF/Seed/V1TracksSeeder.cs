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
        var devopsCat = await EnsureCategoryAsync(db, "DevOps & Cloud", "cloud", 3, ct);
        var archCat = await EnsureCategoryAsync(db, "Architecture & System Design", "cpu", 5, ct);
        var aiCat = await EnsureCategoryAsync(db, "AI & Machine Learning", "sparkles", 6, ct);
        var pmCat = await EnsureCategoryAsync(db, "Product & Project Management", "briefcase", 7, ct);

        // ── 2. Ensure Skills (aligned with roadmap.sh nodes) ──────────────────
        var internet = await EnsureSkillAsync(db, fundCat.Id, "Internet & HTTP", "internet-http", 1,
            "How the internet works, HTTP methods/status codes, DNS, domain names, hosting, and browsers.", ct);
        var git = await EnsureSkillAsync(db, fundCat.Id, "Git & Version Control", "git", 1,
            "Distributed version control, branching, merging, GitHub/GitLab, and pull request workflows.", ct);
        var linux = await EnsureSkillAsync(db, fundCat.Id, "Linux Fundamentals", "linux", 2,
            "Command line, file permissions, process management, and shell scripting.", ct);

        var csharp = await EnsureSkillAsync(db, backendCat.Id, "C#", "csharp", 2,
            "Modern C#, OOP, LINQ, memory management, and asynchronous programming.", ct);
        var sql = await EnsureSkillAsync(db, backendCat.Id, "Relational & NoSQL Databases", "sql-server", 2,
            "SQL, normalization, ACID, transactions, indexing, N+1 problem, and NoSQL concepts.", ct);
        var rest = await EnsureSkillAsync(db, backendCat.Id, "APIs (REST, GraphQL, gRPC)", "rest-api", 2,
            "RESTful APIs, JSON, OpenAPI specs, GraphQL, and gRPC communication.", ct);
        var aspnet = await EnsureSkillAsync(db, backendCat.Id, "ASP.NET Core", "aspnet-core", 3,
            "Web APIs, middleware, dependency injection, and EF Core integration.", ct);
        var redis = await EnsureSkillAsync(db, backendCat.Id, "Caching (CDN & Redis)", "redis", 3,
            "Client-side caching, CDNs, server-side in-memory caching, and Redis.", ct);
        var security = await EnsureSkillAsync(db, backendCat.Id, "Web Security & Auth", "web-security", 3,
            "JWT, OAuth 2.0, OIDC, hashing algorithms, CORS, HTTPS/TLS, and OWASP Top 10.", ct);
        var testing = await EnsureSkillAsync(db, backendCat.Id, "Automated Testing", "automated-testing", 2,
            "Unit testing, integration testing, and functional testing.", ct);

        var htmlCss = await EnsureSkillAsync(db, frontendCat.Id, "HTML5 & Modern CSS", "html-css", 1,
            "Semantic HTML, Flexbox, Grid, responsive design, and Tailwind CSS.", ct);
        var js = await EnsureSkillAsync(db, frontendCat.Id, "JavaScript (ES6+)", "javascript", 2,
            "Closures, event loop, promises, async/await, DOM, and npm.", ct);
        var ts = await EnsureSkillAsync(db, frontendCat.Id, "TypeScript", "typescript", 2,
            "Static typing, generics, interfaces, and type-safe frontend engineering.", ct);
        var react = await EnsureSkillAsync(db, frontendCat.Id, "React", "react", 2,
            "Components, hooks, state management, and component lifecycle.", ct);

        var docker = await EnsureSkillAsync(db, devopsCat.Id, "Docker & Containers", "docker", 2,
            "Containerization, Dockerfile optimization, multi-stage builds, and Docker Compose.", ct);
        var cicd = await EnsureSkillAsync(db, devopsCat.Id, "CI/CD & Cloud Basics", "cicd", 3,
            "GitHub Actions, automated pipelines, AWS basics, and monitoring.", ct);

        // Software Architect skills
        var designPatterns = await EnsureSkillAsync(db, archCat.Id, "Design & Enterprise Patterns", "design-patterns", 3,
            "GoF patterns (Creational, Structural, Behavioral), Repository, Unit of Work, and DTOs.", ct);
        var archStyles = await EnsureSkillAsync(db, archCat.Id, "Architecture Styles & DDD", "clean-architecture", 3,
            "Monolithic, Layered, SOA, Event-Driven Architecture, and Domain-Driven Design.", ct);
        var microservices = await EnsureSkillAsync(db, archCat.Id, "Microservices & Distributed Systems", "distributed-systems", 4,
            "Bounded contexts, API gateways, circuit breakers, message brokers, and eventual consistency.", ct);
        var sysDesign = await EnsureSkillAsync(db, archCat.Id, "System Design & Scalability", "system-design", 4,
            "Load balancing, sharding, replication, CAP theorem, and high-availability patterns.", ct);
        var cloudInfra = await EnsureSkillAsync(db, archCat.Id, "Cloud, Serverless & IaC", "cloud-iac", 4,
            "IaaS/PaaS/SaaS, serverless FaaS, Kubernetes, and Terraform Infrastructure as Code.", ct);

        // AI Engineer skills
        var python = await EnsureSkillAsync(db, aiCat.Id, "Python for AI", "python-ai", 2,
            "Python fundamentals, async HTTP clients, data structures, and environment tooling.", ct);
        var pretrainedModels = await EnsureSkillAsync(db, aiCat.Id, "Pre-trained Models & LLM APIs", "pretrained-models", 2,
            "OpenAI, Gemini, Claude, Hugging Face, Ollama, context windows, and token pricing.", ct);
        var promptEng = await EnsureSkillAsync(db, aiCat.Id, "Prompt Engineering & Structured Outputs", "llm-engineering", 3,
            "System prompts, few-shot prompting, JSON schema outputs, function calling, and evals.", ct);
        var embeddings = await EnsureSkillAsync(db, aiCat.Id, "Embeddings & Semantic Search", "embeddings-search", 3,
            "Vector representations, similarity metrics, and embedding APIs.", ct);
        var vectorDbs = await EnsureSkillAsync(db, aiCat.Id, "Vector Databases", "vector-databases", 3,
            "Storing and indexing embeddings with Pinecone, Qdrant, Chroma, FAISS, and pgvector.", ct);
        var rag = await EnsureSkillAsync(db, aiCat.Id, "RAG (Retrieval-Augmented Generation)", "rag-pipelines", 4,
            "Document ingestion, chunking strategies, retrieval pipelines, and grounding.", ct);
        var aiAgents = await EnsureSkillAsync(db, aiCat.Id, "AI Agents & Tool Use", "rag-agents", 4,
            "Agent loop (Plan/Act/Observe), tool calling, memory, and multi-agent coordination.", ct);

        // Project Manager skills (roadmap.sh/project-management)
        var pmFundamentals = await EnsureSkillAsync(db, pmCat.Id, "Scope, Time & Cost (Triple Constraints)", "pm-fundamentals", 1,
            "Managing scope, schedule, budget, and delivery trade-offs.", ct);
        var roadmapping = await EnsureSkillAsync(db, pmCat.Id, "Roadmapping, WBS & Critical Path", "project-roadmapping", 2,
            "Work breakdown structures, milestones, critical path, and burndown tracking.", ct);
        var agile = await EnsureSkillAsync(db, pmCat.Id, "Agile, Scrum & Kanban Execution", "agile-scrum", 2,
            "Sprint planning, backlog refinement, velocity, retrospectives, and iterative delivery.", ct);
        var stakeholders = await EnsureSkillAsync(db, pmCat.Id, "Stakeholder & RACI Management", "stakeholder-management", 3,
            "Stakeholder register, RACI matrix, alignment, and cross-functional communication.", ct);
        var riskGovernance = await EnsureSkillAsync(db, pmCat.Id, "Risk Management & Governance", "risk-stakeholders", 3,
            "Risk matrices, dependency tracking, mitigation plans, and PSM/PMP/SAFe frameworks.", ct);

        // ── 3. Ensure 5 V1 Tracks (roadmap.sh structure) ──────────────────────
        await EnsureTrackWithStepsAsync(db, "Backend Developer", "backend-developer",
            "roadmap.sh/backend: Internet, backend language, Git, databases, APIs, caching, security, testing, and containers.",
            "server",
            [
                (internet, 1, true, "roadmap.sh — Backend Roadmap", "https://roadmap.sh/backend", ResourceType.Docs),
                (csharp, 2, true, "Microsoft C# Documentation", "https://learn.microsoft.com/dotnet/csharp/", ResourceType.Docs),
                (git, 3, true, "Pro Git Book", "https://git-scm.com/book/en/v2", ResourceType.Docs),
                (sql, 4, true, "Use The Index, Luke (SQL)", "https://use-the-index-luke.com/", ResourceType.Article),
                (rest, 5, true, "RESTful API Guidelines", "https://restfulapi.net/", ResourceType.Docs),
                (aspnet, 6, true, "ASP.NET Core Official Docs", "https://learn.microsoft.com/aspnet/core/", ResourceType.Docs),
                (redis, 7, true, "Redis Documentation", "https://redis.io/docs/", ResourceType.Docs),
                (security, 8, true, "OWASP Top 10", "https://owasp.org/www-project-top-ten/", ResourceType.Docs),
                (testing, 9, true, ".NET Testing Guide", "https://learn.microsoft.com/dotnet/core/testing/", ResourceType.Docs),
                (docker, 10, false, "Docker Get Started", "https://docs.docker.com/get-started/", ResourceType.Docs)
            ], ct);

        await EnsureTrackWithStepsAsync(db, "Full-Stack Developer", "fullstack-developer",
            "roadmap.sh/full-stack: HTML/CSS, JavaScript/TypeScript, React, backend APIs, SQL, Redis, Linux, and CI/CD.",
            "layers",
            [
                (htmlCss, 1, true, "MDN Web Docs — HTML & CSS", "https://developer.mozilla.org/en-US/docs/Learn", ResourceType.Docs),
                (js, 2, true, "JavaScript.info", "https://javascript.info/", ResourceType.Docs),
                (git, 3, true, "Learn Git Branching", "https://learngitbranching.js.org/", ResourceType.Course),
                (ts, 4, true, "TypeScript Handbook", "https://www.typescriptlang.org/docs/handbook/intro.html", ResourceType.Docs),
                (react, 5, true, "React Official Docs", "https://react.dev/learn", ResourceType.Docs),
                (rest, 6, true, "roadmap.sh — Full Stack", "https://roadmap.sh/full-stack", ResourceType.Docs),
                (aspnet, 7, true, "ASP.NET Core Web APIs", "https://learn.microsoft.com/aspnet/core/web-api/", ResourceType.Docs),
                (sql, 8, true, "PostgreSQL / SQL Tutorial", "https://www.postgresql.org/docs/current/tutorial.html", ResourceType.Docs),
                (security, 9, true, "JWT Introduction", "https://jwt.io/introduction", ResourceType.Article),
                (linux, 10, false, "Linux Journey", "https://linuxjourney.com/", ResourceType.Course),
                (cicd, 11, false, "GitHub Actions Docs", "https://docs.github.com/en/actions", ResourceType.Docs)
            ], ct);

        await EnsureTrackWithStepsAsync(db, "Software Architect", "software-architect",
            "roadmap.sh/software-architect: Design patterns, architecture styles, DDD, microservices, system design, security, and cloud.",
            "cpu",
            [
                (designPatterns, 1, true, "Refactoring Guru — Design Patterns", "https://refactoring.guru/design-patterns", ResourceType.Docs),
                (archStyles, 2, true, ".NET Application Architecture Guides", "https://learn.microsoft.com/dotnet/architecture/", ResourceType.Docs),
                (sysDesign, 3, true, "System Design Primer", "https://github.com/donnemartin/system-design-primer", ResourceType.Docs),
                (microservices, 4, true, "roadmap.sh — Software Architect", "https://roadmap.sh/software-architect", ResourceType.Docs),
                (security, 5, true, "OAuth 2.0 Simplified", "https://www.oauth.com/", ResourceType.Docs),
                (cloudInfra, 6, true, "Terraform Documentation", "https://developer.hashicorp.com/terraform/docs", ResourceType.Docs)
            ], ct);

        await EnsureTrackWithStepsAsync(db, "AI Engineer", "ai-engineer",
            "roadmap.sh/ai-engineer: Python, pre-trained models, prompt engineering, embeddings, vector DBs, RAG, and AI agents.",
            "sparkles",
            [
                (python, 1, true, "Official Python Tutorial", "https://docs.python.org/3/tutorial/", ResourceType.Docs),
                (pretrainedModels, 2, true, "roadmap.sh — AI Engineer", "https://roadmap.sh/ai-engineer", ResourceType.Docs),
                (promptEng, 3, true, "Gemini API Documentation", "https://ai.google.dev/gemini-api/docs", ResourceType.Docs),
                (embeddings, 4, true, "Gemini Embeddings Guide", "https://ai.google.dev/gemini-api/docs/embeddings", ResourceType.Docs),
                (vectorDbs, 5, true, "Qdrant Vector DB Docs", "https://qdrant.tech/documentation/", ResourceType.Docs),
                (rag, 6, true, "Anthropic / Prompting & RAG Guide", "https://docs.anthropic.com/en/docs/build-with-claude/prompt-engineering/overview", ResourceType.Article),
                (aiAgents, 7, true, "Building Effective Agents", "https://www.anthropic.com/engineering/building-effective-agents", ResourceType.Article)
            ], ct);

        await EnsureTrackWithStepsAsync(db, "Project Manager", "project-manager",
            "roadmap.sh/project-management: Scope/schedule/cost constraints, WBS & roadmapping, Agile/Scrum, stakeholders, and risk.",
            "briefcase",
            [
                (pmFundamentals, 1, true, "roadmap.sh — IT Project Management", "https://roadmap.sh/project-management", ResourceType.Docs),
                (roadmapping, 2, true, "Atlassian Roadmaps Guide", "https://www.atlassian.com/agile/product-management/product-roadmaps", ResourceType.Article),
                (agile, 3, true, "The Scrum Guide", "https://scrumguides.org/scrum-guide.html", ResourceType.Docs),
                (stakeholders, 4, true, "RACI Matrix Guide", "https://www.atlassian.com/work-management/project-management/raci-chart", ResourceType.Article),
                (riskGovernance, 5, true, "PMI Risk Management Library", "https://www.pmi.org/learning/library", ResourceType.Article)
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
