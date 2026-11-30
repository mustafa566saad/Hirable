# Capability Map: Hirable V1 — Free AI Mentor

- **Status:** Approved
- **Date:** 2026-11-30
- **Ref:** [Statement of Intent](../intent/hirable-v1-redesign.md)

## Modules

| Module id | Responsibility | Depends on | Spec |
|---|---|---|---|
| `identity-and-profile` | User auth (Email + Google), JWT, developer profile & skills | — | [SPEC-identity-and-profile.md](./SPEC-identity-and-profile.md) |
| `roadmaps-and-resources` | Tracks, roadmaps, curated resources, step progress | `identity-and-profile` | [SPEC-roadmaps-and-resources.md](./SPEC-roadmaps-and-resources.md) |
| `milestone-exams` | Milestone exams, skill placement exam, attempt limits, strengths/weaknesses feedback | `identity-and-profile`, `roadmaps-and-resources` | [SPEC-milestone-exams.md](./SPEC-milestone-exams.md) |
| `ai-mock-interviews` | Text AI mock interviews (Gemini), monthly quota, realistic evaluation report | `identity-and-profile`, `roadmaps-and-resources` | [SPEC-ai-mock-interviews.md](./SPEC-ai-mock-interviews.md) |

## Build Order

```text
identity-and-profile ──→ roadmaps-and-resources ──→ milestone-exams
                                                └──→ ai-mock-interviews
```

## Shared Constraints
1. 5 structural tracks (`Backend`, `Fullstack`, `Software Architect`, `AI Engineer`, `Project Manager`).
2. Leverage existing `Hirable.slnx` (`Clean Architecture` + `Modular Monolith`).
3. Isolate AI behind `IAiInterviewService` (`Gemini API` in `Hirable.Infrastructure/AI`) with strict monthly quota.
4. Defer B2B (`Company`, `Credits`, `Search`, `Messaging`, `Admin/KycReview`) and `ExamProctorHub` to V2 via feature flags.
