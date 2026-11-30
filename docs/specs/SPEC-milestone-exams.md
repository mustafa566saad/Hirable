# Spec: milestone-exams — V1

- **Module id:** `milestone-exams`
- **Status:** Approved
- **Depends on:** [SPEC-identity-and-profile.md](./SPEC-identity-and-profile.md), [SPEC-roadmaps-and-resources.md](./SPEC-roadmaps-and-resources.md)
- **Ref:** [capability-map.md](./capability-map.md)

## Objective
Evaluate real developer proficiency via:
1. **Milestone Exams:** Short exams after roadmap steps/milestones.
2. **Skill Placement / Verification Exam:** Experienced developers select claimed skills, take a verification exam on them, and passing skills become `Verified` with matching roadmap steps marked completed.
Both flows enforce **attempt limits + cooldown** and return **Strengths & Weaknesses feedback** after completion.

## Tech Stack & Structure
- .NET 10, `MediatR` CQRS
- Controllers: `ExamController.cs`, `ExamSessionController.cs`
- App: `Hirable.Application/Exams/`
- Core: `Hirable.Core/Entities/Exam/`, `ExamSessionStatus`, `QuestionType`, `VerificationStatus`

## Business Rules
1. **Attempt Limit & Cooldown:** Configurable `MaxAttemptsPerExam` and `CooldownHours` in `appsettings.json`, enforced in `StartExamSessionCommand`.
2. **Placement Exam:** Selected skills start `Claimed`; passing turns them `Verified` and marks linked roadmap steps completed.
3. **Feedback:** `FinishExamSessionCommand` and `GetSessionResultQuery` return score + per-skill/topic `Strengths` and `Weaknesses`.

## Testing Strategy
- **Unit:** Score calculation, attempt limit/cooldown enforcement, strengths/weaknesses generation, placement verification updates.
- **Integration:** Start session → submit answers → finish → verify feedback + roadmap/skill update; reject over-limit attempts.

## Boundaries
- **Always:** Persist full attempt history for V2 data credibility.
- **Ask first:** Modifying `Exam`/`ExamSession` schema.
- **Never:** Enable `ExamProctorHub` live proctoring in V1 (deferred to V2).

## Success Criteria
1. Developer can complete milestone or placement exams and receive Strengths/Weaknesses feedback.
2. Exceeding attempt limit or cooldown is rejected with next-available timestamp.
3. Passing placement exam marks skills `Verified` and updates linked roadmap steps.

## Out of Scope (Deferred to V2)
- Live proctoring (`ExamProctorHub` / `AntiCheatEventType`), company-custom exams.
