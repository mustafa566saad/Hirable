using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hirable.Core.Entities.Catalog;
using Hirable.Core.Entities.Exam;
using Hirable.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hirable.EF;

/// <summary>
/// Seeds initial skills catalog, learning tracks with curriculum, resources, exams, and question bank.
/// </summary>
public static class DataSeeder
{
    public static async Task SeedInitialDataAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Only seed if catalog is empty
        if (await db.SkillCategories.AnyAsync())
        {
            return;
        }

        // ── 1. Skill Categories ───────────────────────────────────────────────
        var backendCat = new SkillCategory { Name = "Backend Development", IconUrl = "server", SortOrder = 1 };
        var frontendCat = new SkillCategory { Name = "Frontend Development", IconUrl = "layout", SortOrder = 2 };
        var devopsCat = new SkillCategory { Name = "DevOps & Cloud", IconUrl = "cloud", SortOrder = 3 };
        var mobileCat = new SkillCategory { Name = "Mobile Development", IconUrl = "smartphone", SortOrder = 4 };
        var fundCat = new SkillCategory { Name = "Fundamentals", IconUrl = "code", SortOrder = 0 };

        db.SkillCategories.AddRange(fundCat, backendCat, frontendCat, devopsCat, mobileCat);
        await db.SaveChangesAsync();

        // ── 2. Skills ─────────────────────────────────────────────────────────
        var gitSkill = new Skill { CategoryId = fundCat.Id, Name = "Git & Version Control", Slug = "git", DifficultyTier = 1, Description = "Distributed version control, branching, merging, pull requests, and Git workflows." };
        var linuxSkill = new Skill { CategoryId = fundCat.Id, Name = "Linux Fundamentals", Slug = "linux", DifficultyTier = 2, Description = "Command line, file permissions, process management, and shell scripting." };

        var csharpSkill = new Skill { CategoryId = backendCat.Id, Name = "C#", Slug = "csharp", DifficultyTier = 2, Description = "Object-oriented programming, modern C# syntax, LINQ, memory management, and asynchronous programming with async/await." };
        var aspnetSkill = new Skill { CategoryId = backendCat.Id, Name = "ASP.NET Core", Slug = "aspnet-core", DifficultyTier = 3, Description = "Building robust web APIs, middleware, dependency injection, authentication, EF Core integration, and performance optimization." };
        var sqlSkill = new Skill { CategoryId = backendCat.Id, Name = "SQL Server & Relational DBs", Slug = "sql-server", DifficultyTier = 2, Description = "Relational database design, querying with SQL, indexing, transactions, and normalization." };
        var redisSkill = new Skill { CategoryId = backendCat.Id, Name = "Redis & Caching", Slug = "redis", DifficultyTier = 3, Description = "In-memory caching, distributed locks, session stores, pub/sub, and cache-aside patterns." };
        var restSkill = new Skill { CategoryId = backendCat.Id, Name = "REST API Architecture", Slug = "rest-api", DifficultyTier = 2, Description = "HTTP semantics, status codes, idempotent methods, resource modeling, and API versioning." };

        var htmlCssSkill = new Skill { CategoryId = frontendCat.Id, Name = "HTML5 & Modern CSS", Slug = "html-css", DifficultyTier = 1, Description = "Semantic HTML, CSS Flexbox, Grid, responsive design, and CSS variables." };
        var jsSkill = new Skill { CategoryId = frontendCat.Id, Name = "JavaScript (ES6+)", Slug = "javascript", DifficultyTier = 2, Description = "Closures, event loop, promises, async/await, DOM manipulation, and modern ES features." };
        var tsSkill = new Skill { CategoryId = frontendCat.Id, Name = "TypeScript", Slug = "typescript", DifficultyTier = 2, Description = "Static typing, generics, interfaces, type narrowing, and TS compiler configuration." };
        var reactSkill = new Skill { CategoryId = frontendCat.Id, Name = "React", Slug = "react", DifficultyTier = 2, Description = "Components, hooks (useState, useEffect, useMemo), state management, and component lifecycle." };
        var nextjsSkill = new Skill { CategoryId = frontendCat.Id, Name = "Next.js", Slug = "nextjs", DifficultyTier = 3, Description = "Server-side rendering, App Router, React Server Components, and static site generation." };

        var dockerSkill = new Skill { CategoryId = devopsCat.Id, Name = "Docker & Containers", Slug = "docker", DifficultyTier = 2, Description = "Containerization, Dockerfile optimization, multi-stage builds, and Docker Compose." };
        var k8sSkill = new Skill { CategoryId = devopsCat.Id, Name = "Kubernetes", Slug = "kubernetes", DifficultyTier = 4, Description = "Pod orchestration, Deployments, Services, Ingress, ConfigMaps, and cluster scaling." };
        var cicdSkill = new Skill { CategoryId = devopsCat.Id, Name = "CI/CD Pipelines", Slug = "cicd", DifficultyTier = 3, Description = "Automated building, testing, linting, and deployment using GitHub Actions and cloud tools." };

        var dartSkill = new Skill { CategoryId = mobileCat.Id, Name = "Dart", Slug = "dart", DifficultyTier = 2, Description = "Strong typing, asynchronous programming, streams, and OOP in Dart." };
        var flutterSkill = new Skill { CategoryId = mobileCat.Id, Name = "Flutter", Slug = "flutter", DifficultyTier = 2, Description = "Cross-platform mobile UI development, widget tree, state management, and native device APIs." };

        db.Skills.AddRange(
            gitSkill, linuxSkill, csharpSkill, aspnetSkill, sqlSkill, redisSkill, restSkill,
            htmlCssSkill, jsSkill, tsSkill, reactSkill, nextjsSkill,
            dockerSkill, k8sSkill, cicdSkill,
            dartSkill, flutterSkill);

        await db.SaveChangesAsync();

        // ── 3. Learning Tracks ────────────────────────────────────────────────
        var backendTrack = new LearningTrack
        {
            Name = "Backend Developer",
            Slug = "backend-developer",
            Description = "Master server-side programming, relational databases, REST APIs, and microservices architecture.",
            IconUrl = "server",
            IsActive = true
        };

        var frontendTrack = new LearningTrack
        {
            Name = "Frontend Developer",
            Slug = "frontend-developer",
            Description = "Become a modern frontend engineer building interactive, responsive web applications with TypeScript and React.",
            IconUrl = "layout",
            IsActive = true
        };

        var fullstackTrack = new LearningTrack
        {
            Name = "Full-Stack Developer",
            Slug = "fullstack-developer",
            Description = "Learn end-to-end web engineering from responsive UIs down to databases, APIs, and containerized deployments.",
            IconUrl = "layers",
            IsActive = true
        };

        var devopsTrack = new LearningTrack
        {
            Name = "DevOps Engineer",
            Slug = "devops-engineer",
            Description = "Learn infrastructure as code, containers, CI/CD automation, and cloud-native orchestration.",
            IconUrl = "cloud",
            IsActive = true
        };

        var mobileTrack = new LearningTrack
        {
            Name = "Mobile Developer",
            Slug = "mobile-developer",
            Description = "Build beautiful cross-platform iOS and Android applications with Dart and Flutter.",
            IconUrl = "smartphone",
            IsActive = true
        };

        db.LearningTracks.AddRange(backendTrack, frontendTrack, fullstackTrack, devopsTrack, mobileTrack);
        await db.SaveChangesAsync();

        // ── 4. Track Skills (Curriculum Sequence) ──────────────────────────────
        // Backend Track
        var b1 = AddTrackSkill(db, backendTrack.Id, gitSkill.Id, 1, true);
        var b2 = AddTrackSkill(db, backendTrack.Id, csharpSkill.Id, 2, true);
        var b3 = AddTrackSkill(db, backendTrack.Id, sqlSkill.Id, 3, true);
        var b4 = AddTrackSkill(db, backendTrack.Id, aspnetSkill.Id, 4, true);
        var b5 = AddTrackSkill(db, backendTrack.Id, restSkill.Id, 5, true);
        var b6 = AddTrackSkill(db, backendTrack.Id, dockerSkill.Id, 6, true);
        var b7 = AddTrackSkill(db, backendTrack.Id, redisSkill.Id, 7, false);

        // Frontend Track
        var f1 = AddTrackSkill(db, frontendTrack.Id, htmlCssSkill.Id, 1, true);
        var f2 = AddTrackSkill(db, frontendTrack.Id, jsSkill.Id, 2, true);
        var f3 = AddTrackSkill(db, frontendTrack.Id, gitSkill.Id, 3, true);
        var f4 = AddTrackSkill(db, frontendTrack.Id, tsSkill.Id, 4, true);
        var f5 = AddTrackSkill(db, frontendTrack.Id, reactSkill.Id, 5, true);
        var f6 = AddTrackSkill(db, frontendTrack.Id, nextjsSkill.Id, 6, false);

        // Full-Stack Track
        AddTrackSkill(db, fullstackTrack.Id, htmlCssSkill.Id, 1, true);
        AddTrackSkill(db, fullstackTrack.Id, jsSkill.Id, 2, true);
        AddTrackSkill(db, fullstackTrack.Id, csharpSkill.Id, 3, true);
        AddTrackSkill(db, fullstackTrack.Id, aspnetSkill.Id, 4, true);
        AddTrackSkill(db, fullstackTrack.Id, reactSkill.Id, 5, true);
        AddTrackSkill(db, fullstackTrack.Id, sqlSkill.Id, 6, true);
        AddTrackSkill(db, fullstackTrack.Id, dockerSkill.Id, 7, true);

        // DevOps Track
        AddTrackSkill(db, devopsTrack.Id, linuxSkill.Id, 1, true);
        AddTrackSkill(db, devopsTrack.Id, gitSkill.Id, 2, true);
        AddTrackSkill(db, devopsTrack.Id, dockerSkill.Id, 3, true);
        AddTrackSkill(db, devopsTrack.Id, cicdSkill.Id, 4, true);
        AddTrackSkill(db, devopsTrack.Id, k8sSkill.Id, 5, true);

        // Mobile Track
        AddTrackSkill(db, mobileTrack.Id, gitSkill.Id, 1, true);
        AddTrackSkill(db, mobileTrack.Id, dartSkill.Id, 2, true);
        AddTrackSkill(db, mobileTrack.Id, flutterSkill.Id, 3, true);
        AddTrackSkill(db, mobileTrack.Id, restSkill.Id, 4, true);

        await db.SaveChangesAsync();

        // ── 5. Curated Learning Resources ─────────────────────────────────────
        db.RoadmapResources.AddRange(
            // C#
            new RoadmapResource { TrackSkillId = b2.Id, Title = "Microsoft Learn: C# Tour & Documentation", Url = "https://learn.microsoft.com/en-us/dotnet/csharp/tour-of-csharp/", ResourceType = ResourceType.Docs, SortOrder = 1 },
            new RoadmapResource { TrackSkillId = b2.Id, Title = "freeCodeCamp: C# Full Course for Beginners", Url = "https://www.youtube.com/watch?v=GhQdlIFylQ8", ResourceType = ResourceType.Video, SortOrder = 2 },
            new RoadmapResource { TrackSkillId = b2.Id, Title = "C# Async/Await Deep Dive", Url = "https://learn.microsoft.com/en-us/dotnet/csharp/asynchronous-programming/", ResourceType = ResourceType.Article, SortOrder = 3 },
            // ASP.NET Core
            new RoadmapResource { TrackSkillId = b4.Id, Title = "Official ASP.NET Core Web API Guide", Url = "https://learn.microsoft.com/en-us/aspnet/core/web-api/", ResourceType = ResourceType.Docs, SortOrder = 1 },
            new RoadmapResource { TrackSkillId = b4.Id, Title = "Clean Architecture in ASP.NET Core", Url = "https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures", ResourceType = ResourceType.Article, SortOrder = 2 },
            // HTML & CSS
            new RoadmapResource { TrackSkillId = f1.Id, Title = "MDN Web Docs: Learn HTML", Url = "https://developer.mozilla.org/en-US/docs/Learn/HTML", ResourceType = ResourceType.Docs, SortOrder = 1 },
            new RoadmapResource { TrackSkillId = f1.Id, Title = "MDN: CSS Flexbox Guide", Url = "https://developer.mozilla.org/en-US/docs/Learn/CSS/CSS_layout/Flexbox", ResourceType = ResourceType.Article, SortOrder = 2 },
            // JavaScript
            new RoadmapResource { TrackSkillId = f2.Id, Title = "JavaScript.info: Modern JavaScript Tutorial", Url = "https://javascript.info/", ResourceType = ResourceType.Course, SortOrder = 1 },
            new RoadmapResource { TrackSkillId = f2.Id, Title = "MDN: JavaScript Guide", Url = "https://developer.mozilla.org/en-US/docs/Web/JavaScript/Guide", ResourceType = ResourceType.Docs, SortOrder = 2 },
            // React
            new RoadmapResource { TrackSkillId = f5.Id, Title = "Official React Documentation (react.dev)", Url = "https://react.dev/", ResourceType = ResourceType.Docs, SortOrder = 1 },
            new RoadmapResource { TrackSkillId = f5.Id, Title = "React Hooks in Depth", Url = "https://react.dev/reference/react", ResourceType = ResourceType.Article, SortOrder = 2 }
        );
        await db.SaveChangesAsync();

        // ── 6. Skill Exams & Question Bank ────────────────────────────────────
        await SeedCsharpExamAsync(db, csharpSkill.Id);
        await SeedJavaScriptExamAsync(db, jsSkill.Id);
        await SeedReactExamAsync(db, reactSkill.Id);
        await SeedDockerExamAsync(db, dockerSkill.Id);
        await SeedSqlExamAsync(db, sqlSkill.Id);
    }

    private static TrackSkill AddTrackSkill(ApplicationDbContext db, int trackId, int skillId, int stageOrder, bool mandatory)
    {
        var ts = new TrackSkill { TrackId = trackId, SkillId = skillId, StageOrder = stageOrder, IsMandatory = mandatory };
        db.TrackSkills.Add(ts);
        return ts;
    }

    private static string HashAnswer(string answer, Guid questionId)
    {
        var normalized = answer.Trim().ToLowerInvariant();
        var saltedInput = $"{questionId:N}:{normalized}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(saltedInput));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static ExamQuestion CreateQuestion(
        Guid examId,
        string questionText,
        QuestionType questionType,
        string[] options,
        string correctAnswer,
        int points,
        int sortOrder,
        string explanation)
    {
        var id = Guid.NewGuid();
        return new ExamQuestion
        {
            Id = id,
            ExamId = examId,
            QuestionText = questionText,
            QuestionType = questionType,
            OptionsJson = JsonSerializer.Serialize(options),
            CorrectAnswerHash = HashAnswer(correctAnswer, id),
            Points = points,
            SortOrder = sortOrder,
            Explanation = explanation,
            IsActive = true
        };
    }

    private static async Task SeedCsharpExamAsync(ApplicationDbContext db, int skillId)
    {
        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            SkillId = skillId,
            Title = "C# Core Competency Exam",
            Description = "Demonstrate solid knowledge of C# fundamentals, OOP, memory management, and modern features.",
            DurationMinutes = 20,
            PassingScorePercent = 70,
            TotalQuestions = 5,
            DifficultyLevel = "Mid",
            IsActive = true
        };
        db.Exams.Add(exam);

        db.ExamQuestions.AddRange(
            CreateQuestion(
                exam.Id,
                "Which keyword in C# ensures that unmanaged resources are deterministically released by invoking Dispose()?",
                QuestionType.MCQ,
                ["using", "lock", "fixed", "volatile"],
                "using",
                20,
                1,
                "The 'using' statement defines a scope at the end of which an IDisposable object will be disposed automatically."
            ),
            CreateQuestion(
                exam.Id,
                "What is the primary difference between a 'class' and a 'struct' in C#?",
                QuestionType.MCQ,
                ["Class is a reference type; struct is a value type", "Class is allocated on stack; struct is on heap", "Struct supports inheritance; class does not", "There is no functional difference"],
                "Class is a reference type; struct is a value type",
                20,
                2,
                "Classes are reference types allocated on the managed heap, whereas structs are value types usually allocated inline/stack."
            ),
            CreateQuestion(
                exam.Id,
                "What will happen if an unhandled exception occurs inside an 'async void' method (excluding event handlers)?",
                QuestionType.MCQ,
                ["It cannot be caught by caller and crashes the process", "It returns a faulted Task", "It is silently ignored by the CLR", "It automatically retries three times"],
                "It cannot be caught by caller and crashes the process",
                20,
                3,
                "Async void methods cannot be awaited and exceptions bubble directly to the SynchronizationContext, terminating the process."
            ),
            CreateQuestion(
                exam.Id,
                "Which LINQ method executes deferred execution (lazy evaluation)?",
                QuestionType.MCQ,
                ["Where()", "ToList()", "ToArray()", "Count()"],
                "Where()",
                20,
                4,
                "Where() returns an IEnumerable that evaluates items lazily when iterated, unlike ToList() or ToArray() which evaluate immediately."
            ),
            CreateQuestion(
                exam.Id,
                "What does the 'record' keyword in C# 9+ provide by default?",
                QuestionType.MCQ,
                ["Value-based equality and non-destructive mutation (with)", "Thread-safe synchronized access", "Automatic database mapping", "Garbage collection exemption"],
                "Value-based equality and non-destructive mutation (with)",
                20,
                5,
                "C# records automatically synthesize value-based equality, GetHashCode, ToString, and support the 'with' expression for cloning."
            )
        );

        await db.SaveChangesAsync();
    }

    private static async Task SeedJavaScriptExamAsync(ApplicationDbContext db, int skillId)
    {
        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            SkillId = skillId,
            Title = "JavaScript (ES6+) Assessment",
            Description = "Assess understanding of closures, asynchronous JavaScript, event loop, and modern syntax.",
            DurationMinutes = 20,
            PassingScorePercent = 70,
            TotalQuestions = 5,
            DifficultyLevel = "Mid",
            IsActive = true
        };
        db.Exams.Add(exam);

        db.ExamQuestions.AddRange(
            CreateQuestion(
                exam.Id,
                "What is the output of 'typeof NaN' in JavaScript?",
                QuestionType.MCQ,
                ["number", "undefined", "object", "nan"],
                "number",
                20,
                1,
                "In JavaScript, NaN (Not-a-Number) is of numeric type according to the IEEE 754 floating-point standard."
            ),
            CreateQuestion(
                exam.Id,
                "Which queue in the JavaScript Event Loop has higher priority for execution after the current call stack completes?",
                QuestionType.MCQ,
                ["Microtask Queue (Promises, queueMicrotask)", "Macrotask Queue (setTimeout, setInterval)", "Render Queue", "I/O Queue"],
                "Microtask Queue (Promises, queueMicrotask)",
                20,
                2,
                "Microtasks (resolved Promise callbacks) are always drained completely before the event loop picks the next macrotask."
            ),
            CreateQuestion(
                exam.Id,
                "What happens when using an arrow function regarding the 'this' context?",
                QuestionType.MCQ,
                ["It lexically binds 'this' from the enclosing scope", "It creates its own dynamic 'this' binding", "'this' is always undefined", "'this' refers to the global window object"],
                "It lexically binds 'this' from the enclosing scope",
                20,
                3,
                "Arrow functions do not define their own 'this'; they inherit 'this' from the enclosing lexical execution context."
            ),
            CreateQuestion(
                exam.Id,
                "Which method creates a deep copy of a simple JSON-compatible object in modern JavaScript natively?",
                QuestionType.MCQ,
                ["structuredClone(obj)", "Object.assign({}, obj)", "{...obj}", "Object.clone(obj)"],
                "structuredClone(obj)",
                20,
                4,
                "structuredClone() is built into modern browsers and Node.js for deep-cloning objects, unlike shallow spread operators."
            ),
            CreateQuestion(
                exam.Id,
                "What is a closure in JavaScript?",
                QuestionType.MCQ,
                ["A function bundled together with references to its lexical environment", "A method to terminate infinite loops", "A keyword used to protect private classes", "A JSON serialization technique"],
                "A function bundled together with references to its lexical environment",
                20,
                5,
                "A closure gives a function access to its outer scope even after the outer function has finished executing."
            )
        );

        await db.SaveChangesAsync();
    }

    private static async Task SeedReactExamAsync(ApplicationDbContext db, int skillId)
    {
        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            SkillId = skillId,
            Title = "React Professional Assessment",
            Description = "Validate skills in React hooks, rendering lifecycle, performance optimization, and state management.",
            DurationMinutes = 20,
            PassingScorePercent = 70,
            TotalQuestions = 5,
            DifficultyLevel = "Mid",
            IsActive = true
        };
        db.Exams.Add(exam);

        db.ExamQuestions.AddRange(
            CreateQuestion(
                exam.Id,
                "Why should list elements in React include a unique 'key' prop?",
                QuestionType.MCQ,
                ["To help React identify which items have changed, been added, or removed during reconciliation", "To apply unique CSS styles", "To bind click event listeners", "To sort the elements alphabetically"],
                "To help React identify which items have changed, been added, or removed during reconciliation",
                20,
                1,
                "Keys give elements a stable identity so the React diffing algorithm reuses DOM nodes rather than recreating them."
            ),
            CreateQuestion(
                exam.Id,
                "When does the cleanup function returned from useEffect execute?",
                QuestionType.MCQ,
                ["Before the effect re-runs and when the component unmounts", "Only when the user navigates away from the page", "Immediately after the JSX renders", "Only when an error is thrown"],
                "Before the effect re-runs and when the component unmounts",
                20,
                2,
                "React executes the cleanup function before executing the effect again with new dependencies and on component unmounting."
            ),
            CreateQuestion(
                exam.Id,
                "What does the useMemo hook do?",
                QuestionType.MCQ,
                ["Caches the result of an expensive calculation between re-renders", "Memorizes DOM event listeners", "Stores data in local storage", "Creates a persistent WebSocket connection"],
                "Caches the result of an expensive calculation between re-renders",
                20,
                3,
                "useMemo caches a computed value across renders until one of its declared dependencies changes."
            ),
            CreateQuestion(
                exam.Id,
                "Which rule applies to React Hooks?",
                QuestionType.MCQ,
                ["Only call hooks at the top level of function components or custom hooks", "Hooks can be called inside loops and if-statements", "Hooks must always be declared as static methods", "Hooks can only be used in class components"],
                "Only call hooks at the top level of function components or custom hooks",
                20,
                4,
                "Hooks must be called in the exact same order on every render; calling them inside conditions violates the rules of hooks."
            ),
            CreateQuestion(
                exam.Id,
                "What is the purpose of React.memo()?",
                QuestionType.MCQ,
                ["Skips re-rendering a component if its props have not changed", "Persists component state across browser tabs", "Executes asynchronous data fetching", "Converts functional components to Web Workers"],
                "Skips re-rendering a component if its props have not changed",
                20,
                5,
                "React.memo is a higher-order component that memoizes the rendered output, preventing re-renders if props are shallowly equal."
            )
        );

        await db.SaveChangesAsync();
    }

    private static async Task SeedDockerExamAsync(ApplicationDbContext db, int skillId)
    {
        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            SkillId = skillId,
            Title = "Docker & Containerization Exam",
            Description = "Assess container packaging, Dockerfile optimization, and networking fundamentals.",
            DurationMinutes = 15,
            PassingScorePercent = 70,
            TotalQuestions = 4,
            DifficultyLevel = "Junior",
            IsActive = true
        };
        db.Exams.Add(exam);

        db.ExamQuestions.AddRange(
            CreateQuestion(
                exam.Id,
                "What is the benefit of multi-stage Docker builds?",
                QuestionType.MCQ,
                ["Significantly reduces final image size by discarding build tools and intermediate artifacts", "Allows running multiple operating systems simultaneously", "Replaces the need for a container registry", "Automatically monitors container CPU usage"],
                "Significantly reduces final image size by discarding build tools and intermediate artifacts",
                25,
                1,
                "Multi-stage builds leave compiler SDKs and build dependencies behind in temporary stages, copying only runtime binaries to production."
            ),
            CreateQuestion(
                exam.Id,
                "Which Dockerfile instruction specifies the command and parameters that cannot be easily overridden at runtime?",
                QuestionType.MCQ,
                ["ENTRYPOINT", "CMD", "RUN", "EXPOSE"],
                "ENTRYPOINT",
                25,
                2,
                "ENTRYPOINT configures a container that will run as an executable; parameters from CMD or docker run append to it."
            ),
            CreateQuestion(
                exam.Id,
                "How do Docker volumes differ from bind mounts?",
                QuestionType.MCQ,
                ["Volumes are completely managed by Docker in a dedicated directory and are platform-independent", "Volumes cannot persist data after container termination", "Bind mounts are encrypted by default", "Volumes only work in Linux containers"],
                "Volumes are completely managed by Docker in a dedicated directory and are platform-independent",
                25,
                3,
                "Docker volumes are managed in Docker's storage space (/var/lib/docker/volumes/) and are safer and easier to back up than host bind mounts."
            ),
            CreateQuestion(
                exam.Id,
                "What does the command 'docker run -d -p 8080:80 nginx' do?",
                QuestionType.MCQ,
                ["Runs Nginx in detached mode mapping host port 8080 to container port 80", "Builds an image with 8080 dependencies", "Exports the container filesystem to port 80", "Stops running containers listening on port 80"],
                "Runs Nginx in detached mode mapping host port 8080 to container port 80",
                25,
                4,
                "-d runs in background (detached), -p 8080:80 binds host port 8080 to container internal port 80."
            )
        );

        await db.SaveChangesAsync();
    }

    private static async Task SeedSqlExamAsync(ApplicationDbContext db, int skillId)
    {
        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            SkillId = skillId,
            Title = "Relational Databases & SQL Exam",
            Description = "Assess relational query design, indexing, transactions, and normalization.",
            DurationMinutes = 20,
            PassingScorePercent = 70,
            TotalQuestions = 4,
            DifficultyLevel = "Mid",
            IsActive = true
        };
        db.Exams.Add(exam);

        db.ExamQuestions.AddRange(
            CreateQuestion(
                exam.Id,
                "What does the ACID 'I' stand for in relational transactions?",
                QuestionType.MCQ,
                ["Isolation", "Inheritance", "Indexability", "Idempotence"],
                "Isolation",
                25,
                1,
                "ACID stands for Atomicity, Consistency, Isolation, and Durability."
            ),
            CreateQuestion(
                exam.Id,
                "What is the main difference between a Clustered and a Non-Clustered index?",
                QuestionType.MCQ,
                ["A clustered index determines the physical storage order of rows in the table (max 1 per table)", "Non-clustered indexes store table rows in memory only", "Clustered indexes can only be created on foreign keys", "A table can have multiple clustered indexes"],
                "A clustered index determines the physical storage order of rows in the table (max 1 per table)",
                25,
                2,
                "The clustered index defines how the actual table data pages are physically sorted on disk; hence only one can exist per table."
            ),
            CreateQuestion(
                exam.Id,
                "Which SQL clause filters the results of aggregated groups produced by GROUP BY?",
                QuestionType.MCQ,
                ["HAVING", "WHERE", "FILTER", "ORDER BY"],
                "HAVING",
                25,
                3,
                "WHERE filters individual rows before grouping; HAVING filters aggregated results after grouping."
            ),
            CreateQuestion(
                exam.Id,
                "What is a SQL injection vulnerability?",
                QuestionType.MCQ,
                ["Executing arbitrary malicious SQL commands by concatenating unsanitized user input into queries", "A database server crash caused by memory leaks", "A deadlock between two concurrent transactions", "Inserting duplicate primary keys into a table"],
                "Executing arbitrary malicious SQL commands by concatenating unsanitized user input into queries",
                25,
                4,
                "SQL injection occurs when user input is directly concatenated into SQL strings rather than utilizing parameterized queries."
            )
        );

        await db.SaveChangesAsync();
    }
}
