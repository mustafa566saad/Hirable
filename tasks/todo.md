# Task List: Hirable V1

**Plan:** [tasks/plan.md](./plan.md)

---

## Phase 1: Foundation, V1 Isolation & Identity (`identity-and-profile`)

### Task 1: Isolate V2 endpoints via Feature Flags & remove empty AuthController
**Description:** Add `FeatureFlags` (`EnableB2B: false`, `EnableProctoring: false`) and a filter/gating mechanism so V2 endpoints (`Company/*`, `Admin/KycReview`, `Messaging/*`, `RegisterCompany`) and `ExamProctorHub` are disabled in V1 without deleting code. Remove empty `Hirable/Controllers/Auth/AuthController.cs`.

**Acceptance criteria:**
- [x] When `EnableB2B = false`, B2B endpoints return `404` or `503`.
- [x] When `EnableProctoring = false`, `ExamProctorHub` is not mapped.
- [x] Empty `Hirable/Controllers/Auth/AuthController.cs` is deleted; `Hirable/Controllers/AuthController.cs` remains intact.

**Verification:**
- [x] `dotnet build Hirable.slnx`
- [x] `dotnet test tests/Hirable.UnitTests/Hirable.UnitTests.csproj`

**Dependencies:** None
**Files:** `Hirable/Program.cs`, `Hirable/appsettings.json`, `Hirable/Filters/FeatureFlagFilter.cs`, `Hirable/Controllers/Auth/AuthController.cs` (delete)
**Scope:** Small (3-4 files)

---

### Task 2: Add Google / Gmail Sign-In
**Description:** Implement `GoogleLoginCommand`, `IGoogleAuthService` / `GoogleAuthService` (ID token verification), and `POST /api/auth/google` returning JWT + Refresh Token.

**Acceptance criteria:**
- [x] Valid Google ID token for new user creates a confirmed `Developer` account and returns JWT + Refresh Token.
- [x] Valid Google ID token for existing email logs in without duplicating the user.
- [x] Invalid token returns `401 Unauthorized`.

**Verification:**
- [x] `dotnet test tests/Hirable.UnitTests/Hirable.UnitTests.csproj --filter GoogleLogin`
- [x] `dotnet build Hirable.slnx`

**Dependencies:** Task 1
**Files:** `Hirable.Application/Common/Interfaces/IGoogleAuthService.cs`, `Hirable.Application/Auth/Commands/GoogleLoginCommand.cs`, `Hirable.Infrastructure/Auth/GoogleAuthService.cs`, `Hirable/Controllers/AuthController.cs`, `tests/Hirable.UnitTests/GoogleLoginTests.cs`
**Scope:** Medium (5 files)

### Checkpoint: After Tasks 1-2
- [x] `dotnet build Hirable.slnx` and unit tests pass
- [x] Email + Google auth work; V2 endpoints isolated

---

## Phase 2: Tracks & Roadmaps (`roadmaps-and-resources`)

### Task 3: Verify existing Tracks & Roadmaps flows with integration tests
**Description:** Review `GetAllTracksQuery`, `EnrollInTrackCommand`, `GetDeveloperRoadmapQuery`, `CompleteRoadmapStepCommand` and add integration tests covering V1 happy paths and duplicate-enrollment guard.

**Acceptance criteria:**
- [ ] Enrolling twice in the same track is rejected cleanly.
- [ ] Roadmap returns ordered steps with resources and updates `RoadmapStepStatus`.

**Verification:**
- [ ] `dotnet test tests/Hirable.IntegrationTests/Hirable.IntegrationTests.csproj --filter Roadmap`
- [ ] `dotnet build Hirable.slnx`

**Dependencies:** Checkpoint 1
**Files:** `Hirable.Application/Roadmaps/`, `tests/Hirable.IntegrationTests/RoadmapFlowTests.cs`
**Scope:** Small (1-2 files)

---

### Task 4: Create idempotent Database Seeder for 5 roadmap.sh-inspired tracks
**Description:** Add `V1TracksSeeder` to seed `Backend`, `Fullstack`, `Software Architect`, `AI Engineer`, and `Project Manager` tracks with initial skill categories, steps, and curated resources.

**Acceptance criteria:**
- [ ] Seeder creates all 5 tracks with initial steps and resources.
- [ ] Re-running seeder is idempotent (no duplicates, no errors).

**Verification:**
- [ ] `dotnet build Hirable.slnx`
- [ ] Manual check via `GET /api/tracks`

**Dependencies:** Task 3
**Files:** `Hirable.EF/Seed/V1TracksSeeder.cs`, `Hirable/Program.cs`
**Scope:** Small (2 files)

### Checkpoint: After Tasks 3-4
- [ ] Build & tests pass; 5 tracks available and enrollable

---

## Phase 3: Milestone & Placement Exams (`milestone-exams`)

### Task 5: Enforce exam attempt limit & cooldown
**Description:** Add configurable `ExamSettings` (`MaxAttemptsPerExam`, `CooldownHours`) in `appsettings.json` and enforce in `StartExamSessionCommand`.

**Acceptance criteria:**
- [ ] Starting an exam beyond max attempts or during cooldown fails with next-available time.
- [ ] Limits are configurable via `appsettings.json`.

**Verification:**
- [ ] `dotnet test tests/Hirable.UnitTests/Hirable.UnitTests.csproj --filter ExamAttemptLimit`
- [ ] `dotnet build Hirable.slnx`

**Dependencies:** Checkpoint 2
**Files:** `Hirable.Application/Exams/Commands/StartExamSessionCommand.cs`, `Hirable/appsettings.json`, `tests/Hirable.UnitTests/ExamAttemptLimitTests.cs`
**Scope:** Small (3 files)

---

### Task 6: Add Strengths & Weaknesses feedback to exam results
**Description:** Extend `FinishExamSessionCommand` and `GetSessionResultQuery` to compute per-skill/topic performance and return `Strengths` and `Weaknesses`.

**Acceptance criteria:**
- [ ] Finishing an exam returns `Strengths` and `Weaknesses` derived from actual answers.
- [ ] `GetSessionResultQuery` returns the same persisted feedback.

**Verification:**
- [ ] `dotnet test tests/Hirable.UnitTests/Hirable.UnitTests.csproj --filter ExamFeedback`
- [ ] `dotnet build Hirable.slnx`

**Dependencies:** Task 5
**Files:** `Hirable.Application/Exams/Dtos/ExamDtos.cs`, `Hirable.Application/Exams/Commands/FinishExamSessionCommand.cs`, `Hirable.Application/Exams/Queries/GetSessionResultQuery.cs`, `tests/Hirable.UnitTests/ExamFeedbackTests.cs`
**Scope:** Medium (4 files)

---

### Task 7: Build Skill Placement / Verification Exam flow
**Description:** Allow experienced developers to select claimed skills and take a placement exam; passing skills become `Verified` and linked roadmap steps are marked completed.

**Acceptance criteria:**
- [ ] Developer can start a placement exam for selected claimed skills.
- [ ] Passing skills update to `Verified` and linked roadmap steps update to completed.
- [ ] Failed skills remain unverified and appear in feedback weaknesses.

**Verification:**
- [ ] `dotnet test tests/Hirable.UnitTests/Hirable.UnitTests.csproj --filter PlacementExam`
- [ ] `dotnet build Hirable.slnx`

**Dependencies:** Task 6
**Files:** `Hirable.Application/Exams/Commands/StartPlacementExamCommand.cs`, `Hirable.Application/Exams/Commands/FinishExamSessionCommand.cs`, `Hirable/Controllers/Exam/ExamSessionController.cs`, `tests/Hirable.UnitTests/PlacementExamTests.cs`
**Scope:** Medium (4 files)

### Checkpoint: After Tasks 5-7
- [ ] All exam, attempt-limit, feedback, and placement tests pass

---

## Phase 4: AI Mock Interviews (`ai-mock-interviews`)

### Task 8: Add MockInterview entities, EF configuration & migration
**Description:** Create `MockInterviewSession`, `MockInterviewMessage`, and `MockInterviewReport` in `Hirable.Core`, configure in `Hirable.EF`, and generate EF migration.

**Acceptance criteria:**
- [ ] Entities have zero external dependencies in `Hirable.Core`.
- [ ] EF migration generates and compiles cleanly.

**Verification:**
- [ ] `dotnet build Hirable.slnx`
- [ ] `dotnet ef migrations add AddMockInterviews --project Hirable.EF --startup-project Hirable`

**Dependencies:** Checkpoint 3
**Files:** `Hirable.Core/Entities/MockInterview/MockInterviewSession.cs`, `MockInterviewMessage.cs`, `MockInterviewReport.cs`, `Hirable.EF/AppDbContext.cs`
**Scope:** Medium (4-5 files)

---

### Task 9: Define `IAiInterviewService` & implement `GeminiAiInterviewService` + Fake
**Description:** Add `IAiInterviewService` in `Hirable.Application`, implement `GeminiAiInterviewService` in `Hirable.Infrastructure/AI` with config-driven API key and token/turn limits, and `FakeAiInterviewService` for tests.

**Acceptance criteria:**
- [ ] `Core` and `Application` have zero direct dependency on Gemini SDK/HTTP details.
- [ ] API key and limits are read from configuration/env only.

**Verification:**
- [ ] `dotnet build Hirable.slnx`
- [ ] `dotnet test tests/Hirable.UnitTests/Hirable.UnitTests.csproj`

**Dependencies:** Task 8
**Files:** `Hirable.Application/Common/Interfaces/IAiInterviewService.cs`, `Hirable.Infrastructure/AI/GeminiAiInterviewService.cs`, `Hirable.Infrastructure/DependencyInjection.cs`, `tests/Hirable.UnitTests/Fakes/FakeAiInterviewService.cs`
**Scope:** Medium (4 files)

---

### Task 10: Implement StartMockInterview (monthly quota) & SendInterviewMessage
**Description:** Implement `StartMockInterviewCommand` enforcing configurable monthly quota (default 3/month) and `SendInterviewMessageCommand` managing interactive follow-ups within max turns.

**Acceptance criteria:**
- [ ] Exceeding monthly quota is rejected with renewal date.
- [ ] Messages persist in `MockInterviewMessage` and respect `MaxTurnsPerSession`.

**Verification:**
- [ ] `dotnet test tests/Hirable.UnitTests/Hirable.UnitTests.csproj --filter MockInterviewQuota`
- [ ] `dotnet build Hirable.slnx`

**Dependencies:** Task 9
**Files:** `Hirable.Application/MockInterviews/Commands/StartMockInterviewCommand.cs`, `SendInterviewMessageCommand.cs`, `Hirable.Application/MockInterviews/Dtos/MockInterviewDtos.cs`, `tests/Hirable.UnitTests/MockInterviewQuotaTests.cs`
**Scope:** Medium (4 files)

---

### Task 11: Implement FinishMockInterview (report), history queries & Controller
**Description:** Implement `FinishMockInterviewCommand` (persisting structured `MockInterviewReport`), history/report queries, and `MockInterviewController` with `[Authorize(Roles = "Developer")]`.

**Acceptance criteria:**
- [ ] Finishing generates & saves `MockInterviewReport` (score, strengths, weaknesses, roadmap recommendations).
- [ ] All endpoints enforce developer ownership and auth.

**Verification:**
- [ ] `dotnet test tests/Hirable.UnitTests/Hirable.UnitTests.csproj`
- [ ] `dotnet test tests/Hirable.IntegrationTests/Hirable.IntegrationTests.csproj`
- [ ] `dotnet build Hirable.slnx`

**Dependencies:** Task 10
**Files:** `Hirable.Application/MockInterviews/Commands/FinishMockInterviewCommand.cs`, `Hirable.Application/MockInterviews/Queries/GetMockInterviewHistoryQuery.cs`, `Hirable/Controllers/Developer/MockInterviewController.cs`, `tests/Hirable.IntegrationTests/MockInterviewFlowTests.cs`
**Scope:** Medium (4 files)

### Checkpoint 4: V1 Complete
- [ ] All unit & integration tests pass; full V1 flow verified
