# Implementation Plan: Hirable V1 — Free AI Mentor

**Source specs:**
- [capability-map.md](../docs/specs/capability-map.md)
- [SPEC-identity-and-profile.md](../docs/specs/SPEC-identity-and-profile.md)
- [SPEC-roadmaps-and-resources.md](../docs/specs/SPEC-roadmaps-and-resources.md)
- [SPEC-milestone-exams.md](../docs/specs/SPEC-milestone-exams.md)
- [SPEC-ai-mock-interviews.md](../docs/specs/SPEC-ai-mock-interviews.md)

## Overview
Leverage existing `Hirable.slnx` (`Clean Architecture` + `Modular Monolith` on `.NET 10`) to launch V1 as a free B2C AI mentor while keeping V2 B2B modules isolated via feature flags:
1. Isolate V2 endpoints (`B2B`, `Proctoring`), clean empty `Controllers/Auth/AuthController.cs`, add **Google/Gmail Sign-In**.
2. Verify `Tracks`/`Roadmaps` and seed the 5 `roadmap.sh`-inspired tracks.
3. Add `milestone-exams` features: **Attempt Limits + Cooldown**, **Strengths/Weaknesses Feedback**, and **Skill Placement Exam**.
4. Build `ai-mock-interviews` vertical slices using **Gemini API** behind `IAiInterviewService` with **2–3/month quota**.

## Architecture Decisions
- **Keep `Hirable.EF` and `Hirable.Infrastructure` separate:** Preserves clean EF migrations without AWS/Stripe/Redis/AI coupling.
- **Feature-flag V2 (`FeatureFlags:EnableB2B`, `FeatureFlags:EnableProctoring`):** Disables B2B & proctoring endpoints in V1 without deleting code.
- **LLM Abstraction (`IAiInterviewService`):** `GeminiAiInterviewService` in `Hirable.Infrastructure/AI`; `FakeAiInterviewService` in tests.

## Task List

### Phase 1: Foundation, V1 Isolation & Identity (`identity-and-profile`)
- [x] **Task 1:** Add `FeatureFlags` filter/config to disable V2 (`B2B` & `Proctoring`) endpoints and delete empty `Controllers/Auth/AuthController.cs`
- [x] **Task 2:** Add Google/Gmail Sign-In (`GoogleLoginCommand` + ID token verification + `POST /api/auth/google`)
- [x] **Checkpoint 1:** Build clean, tests pass, Email + Google auth working, V2 endpoints disabled

### Phase 2: Tracks & Roadmaps (`roadmaps-and-resources`)
- [x] **Task 3:** Verify existing `Tracks`/`Roadmaps` flows and add integration tests
- [x] **Task 4:** Create idempotent `V1TracksSeeder` for the 5 tracks (`Backend`, `Fullstack`, `Software Architect`, `AI Engineer`, `Project Manager`)
- [x] **Checkpoint 2:** 5 tracks seeded, enrollment & roadmap steps/resources verified

### Phase 3: Milestone & Placement Exams (`milestone-exams`)
- [x] **Task 5:** Add configurable attempt limits & cooldown to `StartExamSessionCommand`
- [x] **Task 6:** Add Strengths/Weaknesses feedback to `FinishExamSessionCommand` & `GetSessionResultQuery`
- [ ] **Task 7:** Build Skill Placement Exam flow (`StartPlacementExamCommand` + verify skills + mark roadmap steps completed)
- [ ] **Checkpoint 3:** Exam limits, feedback, and placement verification tests pass

### Phase 4: AI Mock Interviews (`ai-mock-interviews`)
- [ ] **Task 8:** Add `MockInterviewSession`, `MockInterviewMessage`, `MockInterviewReport` entities, EF config & migration
- [ ] **Task 9:** Define `IAiInterviewService`, implement `GeminiAiInterviewService` in `Infrastructure/AI` + `FakeAiInterviewService`
- [ ] **Task 10:** Implement `StartMockInterviewCommand` (monthly quota 2–3/month) & `SendInterviewMessageCommand`
- [ ] **Task 11:** Implement `FinishMockInterviewCommand` (evaluation report), history queries & `MockInterviewController`
- [ ] **Checkpoint 4 (V1 Complete):** Full build & all unit/integration tests pass

## Risks & Mitigations
| Risk | Impact | Mitigation |
|---|---|---|
| High Gemini API cost on free V1 | High | Strict monthly quota (2–3/month) + max turns/tokens per session in config |
| Content authoring bottleneck for 5 tracks | Med | Idempotent seeder supports all 5 structurally; populate core milestones first |
| Regressions in existing `Exams` module | Med | Run unit + integration tests on every task |
