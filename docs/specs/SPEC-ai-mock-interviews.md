# Spec: ai-mock-interviews — V1

- **Module id:** `ai-mock-interviews`
- **Status:** Approved
- **Depends on:** [SPEC-identity-and-profile.md](./SPEC-identity-and-profile.md), [SPEC-roadmaps-and-resources.md](./SPEC-roadmaps-and-resources.md)
- **Ref:** [capability-map.md](./capability-map.md)

## Objective
Provide **text-based interactive AI mock interviews** tailored to the developer's track and level using **Gemini API** (behind `IAiInterviewService`), enforcing a **monthly free quota (2–3/month)** and producing a structured evaluation report (overall score, strengths, weaknesses, roadmap recommendations).

## Tech Stack & Structure
- .NET 10, `MediatR` CQRS
- API: `Hirable/Controllers/Developer/MockInterviewController.cs`
- App: `Hirable.Application/MockInterviews/`, `IAiInterviewService`
- Core: `Hirable.Core/Entities/MockInterview/` (`MockInterviewSession`, `MockInterviewMessage`, `MockInterviewReport`)
- Infra: `Hirable.Infrastructure/AI/` (`GeminiAiInterviewService` + `FakeAiInterviewService` for tests)

## Business Rules
1. **Monthly Quota:** Configurable `MonthlyFreeQuota` (default 3/month). Exceeding quota rejects new sessions with renewal date.
2. **Interactive Flow:** AI asks technical + follow-up questions within configurable `MaxTurnsPerSession` and token caps.
3. **Evaluation Report:** Persisted structured report with overall readiness score, `Strengths`, `Weaknesses`, and recommended roadmap steps.

## Testing Strategy
- **Unit:** Monthly quota enforcement, max-turns enforcement, report parsing with `FakeAiInterviewService`.
- **Integration:** Full flow (start → messages → finish → fetch report/history) using `FakeAiInterviewService` (no real API calls in tests).

## Boundaries
- **Always:** Keep LLM behind `IAiInterviewService`; enforce token and turn limits per session.
- **Ask first:** New NuGet packages, DB migrations for `MockInterview*` entities.
- **Never:** Hardcode API keys, allow unlimited free sessions, or call live Gemini API in automated tests.

## Success Criteria
1. Developer can start a text mock interview, exchange follow-up turns, and retrieve a persisted evaluation report.
2. Monthly quota (2–3/month) is strictly enforced.
3. LLM provider can be swapped in `Hirable.Infrastructure` without touching `Core` or `Application`.

## Out of Scope (Deferred to V2)
- Voice/Video AI interviews; sharing interview reports directly in B2B company search.
