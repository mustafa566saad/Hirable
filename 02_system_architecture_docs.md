# Deliverable 2 — System Architecture & Technical Documentation

---

## 2.1 Architecture Pattern: Modular Monolith + Clean Architecture

### Why Modular Monolith (not Microservices)?

| Factor | Decision |
|---|---|
| Team size | Small team (2-5 devs) → microservices overhead is not justified |
| Deployment | Single deployable unit → simpler CI/CD, debugging, and transactions |
| Modularity | Each domain (Auth, Exams, Roadmaps, B2B) is a vertical module with clear boundaries |
| Future-proofing | Modules communicate via interfaces → can be extracted into services later if scale demands it |

### Clean Architecture Layers

```mermaid
graph TB
    subgraph "Hirable (API Layer)"
        A[Controllers] --> B[Middleware & Filters]
        A --> C[DTOs / ViewModels]
    end

    subgraph "Hirable.Application (New Project)"
        D[Use Cases / Commands / Queries]
        E[Interfaces / Ports]
        F[Validators]
        G[Mapping Profiles]
    end

    subgraph "Hirable.Core (Domain Layer)"
        H[Entities]
        I[Enums & Value Objects]
        J[Domain Events]
        K[Domain Exceptions]
    end

    subgraph "Hirable.EF (Infrastructure Layer)"
        L[DbContext & Configurations]
        M[Repositories]
        N[Migrations]
    end

    subgraph "Hirable.Infrastructure (New Project)"
        O[AWS S3 Service]
        P[AWS SQS Service]
        Q[Redis Service]
        R[Email / SMS Service]
        S[Stripe / Payment Gateway]
    end

    A --> D
    D --> E
    D --> H
    E -.-> M
    E -.-> O
    E -.-> P
    E -.-> Q
    M --> L
    L --> H
```

### Solution Folder Structure

```
Hirable.slnx
│
├── src/
│   ├── Hirable/                          # API Layer (existing project)
│   │   ├── Controllers/
│   │   │   ├── Auth/
│   │   │   │   └── AuthController.cs
│   │   │   ├── Developer/
│   │   │   │   ├── ProfileController.cs
│   │   │   │   ├── SkillsController.cs
│   │   │   │   └── RoadmapController.cs
│   │   │   ├── Exam/
│   │   │   │   ├── ExamController.cs
│   │   │   │   └── ExamSessionController.cs
│   │   │   ├── Company/
│   │   │   │   ├── KycController.cs
│   │   │   │   ├── SearchController.cs
│   │   │   │   └── CreditController.cs
│   │   │   ├── Messaging/
│   │   │   │   └── ConversationController.cs
│   │   │   └── Admin/
│   │   │       ├── KycReviewController.cs
│   │   │       └── AuditController.cs
│   │   ├── Middleware/
│   │   │   ├── ExceptionHandlingMiddleware.cs
│   │   │   ├── BlindHiringMiddleware.cs      # Strips PII from HR responses
│   │   │   └── RequestLoggingMiddleware.cs
│   │   ├── Filters/
│   │   │   ├── KycApprovedFilter.cs          # Blocks HR actions unless KYC = Approved
│   │   │   └── ExamSessionActiveFilter.cs
│   │   ├── Hubs/
│   │   │   └── ExamProctorHub.cs             # SignalR for real-time proctoring
│   │   ├── Program.cs
│   │   └── appsettings.json
│   │
│   ├── Hirable.Application/                 # NEW: Use Cases & Business Logic
│   │   ├── Auth/
│   │   │   ├── Commands/
│   │   │   │   ├── RegisterDeveloperCommand.cs
│   │   │   │   ├── RegisterCompanyCommand.cs
│   │   │   │   └── LoginCommand.cs
│   │   │   └── Queries/
│   │   │       └── GetCurrentUserQuery.cs
│   │   ├── Exams/
│   │   │   ├── Commands/
│   │   │   │   ├── StartExamSessionCommand.cs
│   │   │   │   ├── SubmitAnswerCommand.cs
│   │   │   │   ├── TerminateSessionCommand.cs
│   │   │   │   └── ReportAntiCheatEventCommand.cs
│   │   │   └── Queries/
│   │   │       ├── GetExamBySkillQuery.cs
│   │   │       └── GetSessionResultQuery.cs
│   │   ├── Roadmaps/
│   │   │   ├── Commands/
│   │   │   │   ├── EnrollInTrackCommand.cs
│   │   │   │   └── CompleteRoadmapStepCommand.cs
│   │   │   └── Queries/
│   │   │       └── GetDeveloperRoadmapQuery.cs
│   │   ├── Search/
│   │   │   └── Queries/
│   │   │       └── SearchCandidatesQuery.cs
│   │   ├── Credits/
│   │   │   ├── Commands/
│   │   │   │   ├── PurchaseCreditsCommand.cs
│   │   │   │   └── UnlockCandidateCommand.cs
│   │   │   └── Queries/
│   │   │       └── GetCreditBalanceQuery.cs
│   │   ├── Common/
│   │   │   ├── Interfaces/
│   │   │   │   ├── IApplicationDbContext.cs
│   │   │   │   ├── IFileStorageService.cs
│   │   │   │   ├── ICacheService.cs
│   │   │   │   ├── IQueueService.cs
│   │   │   │   └── ICurrentUserService.cs
│   │   │   ├── Behaviours/
│   │   │   │   ├── ValidationBehaviour.cs
│   │   │   │   └── LoggingBehaviour.cs
│   │   │   └── Exceptions/
│   │   │       ├── NotFoundException.cs
│   │   │       ├── ForbiddenException.cs
│   │   │       └── BusinessRuleException.cs
│   │   └── DependencyInjection.cs
│   │
│   ├── Hirable.Core/                        # Domain Layer (existing project)
│   │   ├── Entities/
│   │   │   ├── Identity/
│   │   │   │   └── ApplicationUser.cs
│   │   │   ├── Developer/
│   │   │   │   ├── DeveloperProfile.cs
│   │   │   │   ├── DeveloperSkill.cs
│   │   │   │   └── DeveloperTrackEnrollment.cs
│   │   │   ├── Company/
│   │   │   │   ├── CompanyProfile.cs
│   │   │   │   ├── CandidateUnlock.cs
│   │   │   │   └── CreditTransaction.cs
│   │   │   ├── Catalog/
│   │   │   │   ├── Skill.cs
│   │   │   │   ├── SkillCategory.cs
│   │   │   │   ├── LearningTrack.cs
│   │   │   │   ├── TrackSkill.cs
│   │   │   │   ├── RoadmapStep.cs
│   │   │   │   └── RoadmapResource.cs
│   │   │   ├── Exam/
│   │   │   │   ├── Exam.cs
│   │   │   │   ├── ExamQuestion.cs
│   │   │   │   ├── ExamSession.cs
│   │   │   │   ├── ExamAnswer.cs
│   │   │   │   └── AntiCheatLog.cs
│   │   │   ├── Messaging/
│   │   │   │   ├── Conversation.cs
│   │   │   │   └── Message.cs
│   │   │   └── System/
│   │   │       ├── Notification.cs
│   │   │       ├── CreditPackage.cs
│   │   │       └── AdminAuditLog.cs
│   │   ├── Enums/
│   │   │   ├── KycStatus.cs
│   │   │   ├── VerificationStatus.cs
│   │   │   ├── ExamSessionStatus.cs
│   │   │   ├── AntiCheatEventType.cs
│   │   │   ├── AntiCheatSeverity.cs
│   │   │   └── TransactionType.cs
│   │   └── ValueObjects/
│   │       └── CandidateNumber.cs
│   │
│   ├── Hirable.EF/                          # Infrastructure - Data (existing project)
│   │   ├── ApplicationDbContext.cs
│   │   ├── Configurations/
│   │   │   ├── DeveloperProfileConfiguration.cs
│   │   │   ├── CompanyProfileConfiguration.cs
│   │   │   ├── ExamSessionConfiguration.cs
│   │   │   ├── AntiCheatLogConfiguration.cs
│   │   │   ├── CreditTransactionConfiguration.cs
│   │   │   └── ... (one per entity)
│   │   ├── Repositories/
│   │   │   ├── DeveloperRepository.cs
│   │   │   ├── ExamRepository.cs
│   │   │   └── SearchRepository.cs
│   │   ├── Migrations/
│   │   └── DependencyInjection.cs
│   │
│   └── Hirable.Infrastructure/              # NEW: External Services
│       ├── Storage/
│       │   └── S3FileStorageService.cs
│       ├── Queue/
│       │   └── SqsQueueService.cs
│       ├── Cache/
│       │   └── RedisCacheService.cs
│       ├── Email/
│       │   └── SesEmailService.cs
│       ├── Payment/
│       │   └── StripePaymentService.cs
│       └── DependencyInjection.cs
│
└── tests/
    ├── Hirable.UnitTests/
    ├── Hirable.IntegrationTests/
    └── Hirable.E2E/
```

> [!TIP]
> The existing solution already has the `Hirable` (API), `Hirable.Core` (Domain), and `Hirable.EF` (Data) projects on .NET 10. We add two new projects: `Hirable.Application` and `Hirable.Infrastructure`. The dependency flow is: **API → Application → Core ← EF ← Infrastructure**.

---

## 2.2 Anti-Cheat Engine — Detailed Technical Flow

### State Machine

```mermaid
stateDiagram-v2
    [*] --> Initializing : Developer clicks "Start Exam"

    Initializing --> CameraCheck : Request WebRTC permissions
    CameraCheck --> ScreenShareCheck : Camera granted
    CameraCheck --> Rejected : Camera denied

    ScreenShareCheck --> Ready : Screen share granted
    ScreenShareCheck --> Rejected : Screen share denied

    Ready --> InProgress : All checks passed → Create ExamSession in DB

    InProgress --> InProgress : Submit answer / Next question
    InProgress --> SnapshotCapture : Timer tick (every 30s)
    SnapshotCapture --> InProgress : Snapshot uploaded to S3

    InProgress --> ViolationDetected : Anti-cheat event triggered
    ViolationDetected --> InProgress : Warning severity → log & continue
    ViolationDetected --> Terminated : Critical severity → auto-terminate

    InProgress --> Completed : All questions answered OR time expired
    InProgress --> Expired : Timer reached 0 with unanswered questions

    Terminated --> [*]
    Completed --> [*]
    Expired --> [*]
    Rejected --> [*]
```

### Frontend → Backend Communication Flow

```
┌─────────────────────────────────────────────────────────────────┐
│                        FRONTEND (React/Angular)                  │
│                                                                  │
│  1. Developer clicks "Start Exam for [Skill]"                    │
│     └─► POST /api/exam-sessions { examId }                      │
│         ← 201 { sessionId, questions[], durationMs }             │
│                                                                  │
│  2. Initialize Proctoring Layer:                                 │
│     ├─► navigator.mediaDevices.getUserMedia({ video: true })     │
│     ├─► navigator.mediaDevices.getDisplayMedia()                 │
│     └─► Connect SignalR Hub: /hubs/exam-proctor?sessionId=X      │
│                                                                  │
│  3. Start Exam Timer (client-side countdown, server authoritative│
│                                                                  │
│  4. Every 30 seconds (interval):                                 │
│     ├─► Capture webcam frame → canvas.toBlob('image/webp', 0.6) │
│     ├─► POST /api/exam-sessions/{id}/snapshot (multipart/form)   │
│     │   Backend: Upload to S3, log AntiCheatLog(Snapshot)        │
│     └─► (Optional) Run face-api.js locally for face count        │
│         If faces ≠ 1 → SignalR: reportViolation(FaceNotDetected) │
│                                                                  │
│  5. Page Visibility API:                                         │
│     document.addEventListener('visibilitychange', () => {        │
│       if (document.hidden) {                                     │
│         SignalR: reportViolation(TabSwitch)                       │
│         // Backend logs Critical event → auto-terminate           │
│       }                                                          │
│     });                                                          │
│                                                                  │
│  6. Screen Share Monitor:                                        │
│     screenStream.getVideoTracks()[0].onended = () => {           │
│       SignalR: reportViolation(ScreenShareStopped)               │
│       // Backend logs Critical event → auto-terminate             │
│     };                                                           │
│                                                                  │
│  7. Submit Answer:                                               │
│     POST /api/exam-sessions/{id}/answers                         │
│     { questionId, submittedAnswer }                              │
│                                                                  │
│  8. Finish:                                                      │
│     POST /api/exam-sessions/{id}/finish                          │
│     ← 200 { scorePercent, passed, verifiedSkills[] }             │
└─────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────┐
│                        BACKEND (ASP.NET Core)                    │
│                                                                  │
│  ExamProctorHub.cs (SignalR):                                    │
│  ├─ OnConnected: Validate session, store connectionId in Redis   │
│  ├─ ReportViolation(sessionId, eventType):                       │
│  │   ├─ Insert AntiCheatLog (append-only)                        │
│  │   ├─ Increment Redis counter: anticheat:violations:{id}       │
│  │   ├─ If eventType == TabSwitch OR ScreenShareStopped:         │
│  │   │   └─ ExamSession.Status = Terminated                      │
│  │   │      ExamSession.TerminationReason = eventType             │
│  │   │      → Push "session_terminated" to client via SignalR    │
│  │   └─ If eventType == FaceNotDetected (Warning):               │
│  │       └─ If count > 3 in 5 min → escalate to Critical         │
│  │                                                               │
│  ExamSessionController.cs:                                       │
│  ├─ POST /start: Create ExamSession, set Redis exam lock         │
│  ├─ POST /answers: Validate session active, record answer        │
│  ├─ POST /snapshot: Upload to S3, log event                      │
│  └─ POST /finish:                                                │
│      ├─ Grade all ExamAnswers                                    │
│      ├─ Update ExamSession (ScorePercent, Passed)                │
│      ├─ If Passed: Update DeveloperSkill.VerificationStatus      │
│      ├─ If from Roadmap: Update RoadmapStep.Status = Verified    │
│      ├─ Enqueue SQS job: "ProcessExamResult"                     │
│      │   (generate notification, update track progress %)        │
│      └─ Clear Redis session data                                 │
└─────────────────────────────────────────────────────────────────┘
```

### Anti-Cheat Event Severity Rules

| Event | Severity | Action |
|---|---|---|
| `TabSwitch` (Page Visibility hidden) | **Critical** | Immediately terminate session. No second chance. |
| `ScreenShareStopped` | **Critical** | Immediately terminate session. |
| `FaceNotDetected` (single occurrence) | **Warning** | Log + in-app warning to user. |
| `FaceNotDetected` (>3 in 5 min) | **Critical** | Auto-terminate session. |
| `MultipleMonitors` detected | **Warning** | Log. Admin review post-exam. |
| `Snapshot` (routine capture) | **Info** | Upload to S3, append log. Retention: 90 days. |

---

## 2.3 Security & Authentication Architecture

### JWT Token Strategy

```mermaid
sequenceDiagram
    participant Client
    participant API
    participant Redis
    participant DB

    Client->>API: POST /api/auth/login { email, password }
    API->>DB: Validate credentials (ASP.NET Identity)
    DB-->>API: User + Roles

    API->>API: Generate AccessToken (JWT, 15 min TTL)
    Note right of API: Claims: UserId, Role, Email<br/>KycStatus (if HR)
    API->>API: Generate RefreshToken (opaque, 7 day TTL)
    API->>Redis: Store RefreshToken → UserId mapping
    API-->>Client: { accessToken, refreshToken, expiresIn }

    Note over Client: AccessToken in Authorization header<br/>RefreshToken in HttpOnly cookie

    Client->>API: POST /api/auth/refresh { refreshToken }
    API->>Redis: Validate & rotate refresh token
    Redis-->>API: UserId
    API->>API: Issue new AccessToken + new RefreshToken
    API-->>Client: { accessToken, refreshToken, expiresIn }
```

### JWT Claims Structure

```json
{
  "sub": "a1b2c3d4-...",            // UserId
  "email": "dev@example.com",
  "role": ["Developer"],             // or ["HR"], ["Admin"]
  "profileId": "x9y8z7-...",        // DeveloperProfileId or CompanyProfileId
  "kycStatus": "Approved",           // Only for HR role
  "iat": 1694000000,
  "exp": 1694000900                  // 15 min
}
```

### Role-Based Access Control (RBAC) Matrix

| Endpoint Group | Developer | HR (Pending KYC) | HR (Approved) | Admin |
|---|---|---|---|---|
| `GET /api/profile/me` | ✅ | ✅ | ✅ | ✅ |
| `POST /api/exam-sessions` | ✅ | ❌ | ❌ | ❌ |
| `GET /api/search/candidates` | ❌ | ❌ | ✅ | ✅ |
| `POST /api/credits/unlock` | ❌ | ❌ | ✅ | ✅ |
| `POST /api/admin/kyc/review` | ❌ | ❌ | ❌ | ✅ |
| `GET /api/admin/audit-logs` | ❌ | ❌ | ❌ | ✅ |

### Implementation in ASP.NET Core

```csharp
// Custom Authorization Policies
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("DeveloperOnly", policy =>
        policy.RequireRole("Developer"));

    options.AddPolicy("ApprovedHR", policy =>
        policy.RequireRole("HR")
              .RequireClaim("kycStatus", "Approved"));

    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"));
});

// Controller Usage
[Authorize(Policy = "ApprovedHR")]
[HttpGet("search/candidates")]
public async Task<IActionResult> SearchCandidates([FromQuery] CandidateSearchDto filters)
{
    // Query only returns: CandidateNumber, VerifiedSkills, RoadmapProgress
    // NEVER returns: FirstName, LastName, Email, Phone
}
```

### Blind Hiring Enforcement — How PII Is Blurred

The blind hiring principle is enforced at **three layers**:

```
Layer 1: Database Query (EF Core Projection)
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
SELECT
    dp.CandidateNumber,           -- ✅ Anonymous ID
    ds.SkillId, ds.BestScore,     -- ✅ Verified skills
    dte.ProgressPercent,          -- ✅ Roadmap progress
    dp.YearsOfExperience,         -- ✅ Non-PII
    dp.CountryCode                -- ✅ Non-PII
    -- dp.FirstName               ❌ NEVER selected
    -- dp.LastName                ❌ NEVER selected
    -- dp.Email                   ❌ NEVER selected
    -- dp.Phone                   ❌ NEVER selected
FROM DeveloperProfiles dp
JOIN DeveloperSkills ds ON ds.DeveloperProfileId = dp.Id
LEFT JOIN DeveloperTrackEnrollments dte ON dte.DeveloperProfileId = dp.Id
WHERE ds.VerificationStatus = 'Passed'

Layer 2: Application DTO (separate DTOs for blind vs. unlocked)
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// BlindCandidateDto - used in search results
public record BlindCandidateDto(
    string CandidateNumber,
    List<VerifiedSkillDto> Skills,
    int? RoadmapProgressPercent,
    int YearsOfExperience,
    string CountryCode
);

// UnlockedCandidateDto - only after spending credits
public record UnlockedCandidateDto(
    string CandidateNumber,
    string FirstName,              // 🔓 Revealed
    string LastName,               // 🔓 Revealed
    string Email,                  // 🔓 Revealed
    string Phone,                  // 🔓 Revealed
    List<VerifiedSkillDto> Skills,
    // ...
);

Layer 3: API Middleware (safety net)
━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
BlindHiringMiddleware intercepts all responses for HR role.
If response JSON contains any PII field AND the company has NOT
unlocked that specific candidate → strips those fields.
This is a defense-in-depth measure in case a developer accidentally
uses the wrong DTO.
```

### Unlock Flow

```mermaid
sequenceDiagram
    participant HR
    participant API
    participant DB

    HR->>API: POST /api/credits/unlock { candidateNumber }
    API->>DB: Check CandidateUnlocks (already unlocked?)
    alt Already Unlocked
        DB-->>API: Existing unlock record
        API-->>HR: 200 + UnlockedCandidateDto (no charge)
    else Not Unlocked
        API->>DB: Check CompanyProfile.CreditBalance ≥ 1
        alt Insufficient Credits
            API-->>HR: 402 Payment Required
        else Has Credits
            API->>DB: BEGIN TRANSACTION
            API->>DB: INSERT CandidateUnlocks
            API->>DB: INSERT CreditTransactions (type=Unlock, credits=-1)
            API->>DB: UPDATE CompanyProfile SET CreditBalance -= 1
            API->>DB: COMMIT
            API->>DB: SELECT PII from DeveloperProfile
            API-->>HR: 200 + UnlockedCandidateDto
        end
    end
```

---

## 2.4 Background Job Architecture (AWS SQS)

| Queue | Producer | Consumer | Purpose |
|---|---|---|---|
| `hirable-exam-results` | ExamSessionController (finish) | Worker Service | Grade exam, update skill verification, recalculate roadmap progress, send notification |
| `hirable-kyc-review` | KycController (submit) | Worker Service | Notify admins of new KYC submission, upload docs to S3 |
| `hirable-notifications` | Various | Worker Service | Send email/push notifications |
| `hirable-snapshot-cleanup` | Scheduled (cron) | Worker Service | Delete S3 snapshots older than 90 days |

---

## 2.5 Caching Strategy (Redis)

| Data | Cache? | TTL | Invalidation |
|---|---|---|---|
| Skill catalog | ✅ | 1 hour | On admin CRUD |
| Learning tracks | ✅ | 1 hour | On admin CRUD |
| HR search results | ✅ | 5 min | Time-based |
| Active exam session state | ✅ (primary store) | Exam duration + 5 min | On session end |
| Developer profile (own) | ❌ | — | Always fresh |
| Credit balance | ❌ | — | Transactional accuracy required |
