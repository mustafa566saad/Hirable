# Spec: identity-and-profile — V1

- **Module id:** `identity-and-profile`
- **Status:** Approved
- **Ref:** [capability-map.md](./capability-map.md) | [hirable-v1-redesign.md](../intent/hirable-v1-redesign.md)

## Objective
Enable developers to register/login via Email+Password or **Google/Gmail Sign-In** (JWT), manage their profile and skills, and expose a shareable public profile (`GetPublicProfile`), keeping claimed vs. verified skills separate for V2 readiness.

## Tech Stack
- .NET 10 (`net10.0`), ASP.NET Core Web API, `MediatR` CQRS
- SQL Server via EF Core 10 (`Hirable.EF`)
- JWT + Google ID Token verification (`Hirable.Infrastructure/Auth`)

## Commands
```bash
dotnet build Hirable.slnx
dotnet run --project Hirable/Hirable.csproj
dotnet test tests/Hirable.UnitTests/Hirable.UnitTests.csproj
dotnet test tests/Hirable.IntegrationTests/Hirable.IntegrationTests.csproj
```

## Project Structure
- `Hirable/Controllers/AuthController.cs` (delete empty `Hirable/Controllers/Auth/AuthController.cs`)
- `Hirable/Controllers/Developer/ProfileController.cs`, `SkillsController.cs`
- `Hirable.Application/Auth/`, `Hirable.Application/Developers/`
- `Hirable.Core/Entities/Identity/`, `Hirable.Core/Entities/Developer/`

## Code Style
Primary constructors on `ControllerBase`, `ISender`, `CancellationToken ct`, `[Authorize(Roles = "Developer")]`, `[ProducesResponseType]`.

## Testing Strategy
- **Unit (`Hirable.UnitTests`):** Validators, profile/skill rules, Google login command logic.
- **Integration (`Hirable.IntegrationTests`):** Register → Login → Profile/Skills CRUD → `401` when unauthenticated.

## Boundaries
- **Always:** Validate inputs, pass `CancellationToken ct`, separate claimed vs. verified skills.
- **Ask first:** Schema/migration changes to `Identity`/`Developer`, new NuGet packages.
- **Never:** Store plaintext secrets, allow editing another user's profile, expose `Company` roles in V1.

## Success Criteria
1. Email/password and Google Sign-In issue valid JWT + Refresh Token.
2. Authenticated developer can read/update profile and add/remove skills; unauthenticated requests return `401`.
3. Public profile is accessible by `candidateNumber`.
4. Unit and integration tests pass.

## Out of Scope (Deferred to V2)
- `Company/KycController`, `Admin/KycReviewController`, `BlindHiringMiddleware`, GitHub/LinkedIn OAuth.
