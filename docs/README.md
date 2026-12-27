# Hirable | A learning roadmap with interview practice

## The problem

Finishing a programming course leaves two questions unanswered. **Can I explain what I learned in an interview? What should I practice next?**

A checklist can show which lessons I finished. It tells me very little about how well I can apply the material or explain a decision under questioning.

## How I approached it

I built **Hirable** as my graduation project to connect guided study, milestone exams and AI mock interviews in one backend. My goal is to give developers a clear next step after each assessment.

Imagine a learner who finishes a topic but struggles with several exam questions. Hirable can identify areas to review from the missed answers. The learner can then practice explaining their reasoning in a mock interview and revisit the report afterward.

**Current stage** · V1 backend in development. The first release focuses on free mentorship for programmers.

## What I built

| Capability | Engineering detail | Source |
|---|---|---|
| Learning roadmaps | Repeating an enrollment request returns the existing enrollment. Completing a step updates progress and unlocks the next one. | [Roadmap tests](tests/Hirable.IntegrationTests/RoadmapFlowTests.cs) |
| Exam feedback | Feedback distinguishes correct answers, missed questions and empty sessions. | [Feedback tests](tests/Hirable.UnitTests/ExamFeedbackTests.cs) |
| AI mock interviews | The API supports starting a session, exchanging messages, finishing the interview and retrieving reports and history. | [Interview API](src/Hirable/Controllers/Developer/MockInterviewController.cs) |
| Usage limits | A monthly quota limits free interview sessions and provides a renewal date when the limit is reached. | [Quota tests](tests/Hirable.UnitTests/MockInterviewQuotaTests.cs) |

## Proof from the code

One behavior I wanted to verify was what happens when a learner returns after completing a step. In a [two-step integration test](tests/Hirable.IntegrationTests/RoadmapFlowTests.cs), the first step becomes verified, the second becomes available, and the completed roadmap still shows full progress when fetched again.

```csharp
Assert.Equal(50, afterStep1.ProgressPercent);
Assert.Equal("Verified", afterStep1.Steps[0].Status);
Assert.Equal("Available", afterStep1.Steps[1].Status);
```

These percentages describe the test scenario. They do not measure learner outcomes.

**Local verification on .NET 10** · 54 unit tests and 4 selected integration tests passed. No failures or skips in these runs.

The [interview integration tests](tests/Hirable.IntegrationTests/MockInterviewFlowTests.cs) use an in-memory database and a simulated AI service. They check session behavior and saved reports. Live Gemini feedback quality still needs separate evaluation.

To repeat these checks with the .NET 10 SDK, run from the repository root.

```bash
dotnet test tests/Hirable.UnitTests
dotnet test tests/Hirable.IntegrationTests --filter "FullyQualifiedName~RoadmapFlowTests|FullyQualifiedName~MockInterviewFlowTests"
```

## Architecture

I chose a **modular monolith** because I’m building Hirable independently. One deployable application keeps operations manageable while separate modules organize learning, exams and interviews. Keeping the AI provider behind an interface also lets me test the interview workflow without making live model calls.

**Stack** · C# · ASP.NET Core 10 · Entity Framework Core · SQL Server · Redis · Gemini

[Architecture decision](docs/decisions/ADR-001-v1-b2c-first-modular-monolith.md) · [Data model](src/Hirable.EF/ApplicationDbContext.cs) · [Infrastructure](src/Hirable.Infrastructure/DependencyInjection.cs)

## Where Hirable goes next

### V1 · Make feedback useful to learners

Start with one or two programming tracks. Review the learning resources and compare AI feedback with human judgments on sample interviews. The question I want to answer first is whether learners can identify what to practice next and return to work on it.

### V2 · Connect demonstrated skills with hiring

Once Hirable has active learners, meaningful assessment records and funding or operating-cost coverage, I plan to introduce a company portal. The roadmap includes employer verification, candidate search by assessed skills, blind hiring, messaging and a credit system. Higher-stakes assessments may also need live proctoring.

### V3 · Adapt the model to other fields

Explore design, product management, marketing and data. The central challenge is deciding what credible evidence of skill looks like in each field. A design critique, for example, would need different evaluation criteria from a programming interview.

[Full product roadmap](docs/roadmap/product-roadmap.md) · [V1 scope](docs/specs/v1-mentor-mvp-spec.md)
