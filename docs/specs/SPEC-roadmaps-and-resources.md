# Spec: roadmaps-and-resources — V1

- **Module id:** `roadmaps-and-resources`
- **Status:** Approved
- **Depends on:** [SPEC-identity-and-profile.md](./SPEC-identity-and-profile.md)
- **Ref:** [capability-map.md](./capability-map.md)

## Objective
Provide structured, `roadmap.sh`-inspired learning tracks with curated resources and step-by-step progress tracking, supporting 5 tracks structurally:
1. Backend Developer
2. Full-Stack Developer
3. Software Architect
4. AI Engineer
5. Project Manager

## Tech Stack & Structure
- .NET 10, `MediatR` CQRS
- Controllers: `LearningTracksController.cs`, `RoadmapController.cs`, `SkillCategoriesController.cs`
- App: `Hirable.Application/Tracks/`, `Roadmaps/`, `Catalog/`
- Core: `LearningTrack`, `RoadmapStep`, `Resource`, `RoadmapStepStatus`, `TrackEnrollmentStatus`, `ResourceType`

## Commands
```bash
dotnet build Hirable.slnx
dotnet test tests/Hirable.UnitTests/Hirable.UnitTests.csproj
dotnet test tests/Hirable.IntegrationTests/Hirable.IntegrationTests.csproj
```

## Testing Strategy
- **Unit:** Step status transitions (`RoadmapStepStatus`), duplicate enrollment prevention.
- **Integration:** List tracks, enroll, fetch roadmap with curated resources, update step status.

## Boundaries
- **Always:** Keep tracks, steps, and resources data-driven in DB for V3 multi-domain expansion.
- **Ask first:** Modifying `LearningTrack`, `RoadmapStep`, or `Resource` entities.
- **Never:** Generate unverified AI resource URLs at runtime in V1.

## Success Criteria
1. Developer can browse the 5 tracks and enroll without duplicates.
2. Roadmap returns ordered steps with `ResourceType`-tagged resources and current progress.
3. Step statuses update accurately (including via placement exam verification).
4. Adding new tracks/domains requires DB data only, no code changes.

## Out of Scope (Deferred)
- Real-time AI-generated roadmaps per user; non-tech/non-PM domains (V3).
