# Deliverable 1 — Database Schema & Entity-Relationship Diagram

## 1.1 Design Philosophy

The schema follows three core principles:

| Principle | Implementation |
|---|---|
| **Identity ≠ Profile** | `AspNetUsers` (Identity) is the authentication record. `DeveloperProfiles` and `CompanyProfiles` are separate, optional 1:1 extensions keyed by `UserId`. A user is never forced into a single role at the DB level. |
| **Blind Hiring by Default** | PII (name, email, phone, photo) lives *only* in `DeveloperProfiles`. The search/matchmaking layer queries `DeveloperSkills` + `RoadmapProgress` and returns an opaque `CandidateNumber` (GUID). PII is never projected unless the company spends an unlock credit. |
| **Exam Integrity is Immutable** | `ExamSessions` and `AntiCheatLogs` are append-only. Scores are written once when the proctor pipeline finalises. No UPDATE/DELETE on these tables at the application level. |

---

## 1.2 Entity-Relationship Diagram (Mermaid.js)

```mermaid
erDiagram

    %% ───────────────── IDENTITY & ROLES ─────────────────
    AspNetUsers {
        uniqueidentifier Id PK
        nvarchar Email
        nvarchar PasswordHash
        bit EmailConfirmed
        bit TwoFactorEnabled
        datetimeoffset CreatedAt
        datetimeoffset LastLoginAt
    }

    AspNetRoles {
        uniqueidentifier Id PK
        nvarchar Name
    }

    AspNetUserRoles {
        uniqueidentifier UserId FK
        uniqueidentifier RoleId FK
    }

    AspNetUsers ||--o{ AspNetUserRoles : "has"
    AspNetRoles ||--o{ AspNetUserRoles : "assigned to"

    %% ───────────────── DEVELOPER PROFILE ─────────────────
    DeveloperProfiles {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK "UK"
        nvarchar CandidateNumber "UK, auto-GUID"
        nvarchar FirstName
        nvarchar LastName
        nvarchar Phone
        nvarchar CountryCode
        nvarchar City
        nvarchar AvatarUrl
        nvarchar Bio
        int YearsOfExperience
        nvarchar GithubUrl
        nvarchar LinkedInUrl
        nvarchar PortfolioUrl
        bit IsProfilePublic
        datetimeoffset CreatedAt
        datetimeoffset UpdatedAt
    }

    AspNetUsers ||--o| DeveloperProfiles : "has (1:1)"

    %% ───────────────── COMPANY / HR PROFILE ─────────────────
    CompanyProfiles {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK "UK"
        nvarchar CompanyName
        nvarchar CompanyWebsite
        nvarchar TaxId
        nvarchar CommercialRegNumber
        nvarchar KycDocumentUrl "S3 path"
        nvarchar KycStatus "Pending | Approved | Rejected"
        nvarchar RejectionReason
        uniqueidentifier ApprovedByAdminId FK
        datetimeoffset KycSubmittedAt
        datetimeoffset KycReviewedAt
        int CreditBalance
        datetimeoffset CreatedAt
        datetimeoffset UpdatedAt
    }

    AspNetUsers ||--o| CompanyProfiles : "has (1:1)"

    %% ───────────────── SKILLS CATALOG ─────────────────
    SkillCategories {
        int Id PK
        nvarchar Name "e.g. Backend, Frontend, DevOps"
        nvarchar IconUrl
        int SortOrder
    }

    Skills {
        int Id PK
        int CategoryId FK
        nvarchar Name "e.g. C#, React, Docker"
        nvarchar Slug "UK"
        nvarchar Description
        nvarchar IconUrl
        int DifficultyTier "1-5"
        bit IsActive
    }

    SkillCategories ||--o{ Skills : "contains"

    %% ───────────────── DEVELOPER ↔ SKILLS (M:N) ─────────────────
    DeveloperSkills {
        uniqueidentifier Id PK
        uniqueidentifier DeveloperProfileId FK
        int SkillId FK
        nvarchar VerificationStatus "Unverified | Passed | Failed"
        int BestScore
        uniqueidentifier VerifiedByExamSessionId FK
        datetimeoffset VerifiedAt
        datetimeoffset CreatedAt
    }

    DeveloperProfiles ||--o{ DeveloperSkills : "claims"
    Skills ||--o{ DeveloperSkills : "claimed by"

    %% ───────────────── EXAM ENGINE ─────────────────
    Exams {
        uniqueidentifier Id PK
        int SkillId FK
        nvarchar Title
        nvarchar Description
        int DurationMinutes
        int PassingScorePercent
        int TotalQuestions
        nvarchar DifficultyLevel "Junior | Mid | Senior"
        bit IsActive
        datetimeoffset CreatedAt
    }

    Skills ||--o{ Exams : "tested by"

    ExamQuestions {
        uniqueidentifier Id PK
        uniqueidentifier ExamId FK
        nvarchar QuestionText
        nvarchar QuestionType "MCQ | CodeChallenge | FillBlank"
        nvarchar OptionsJson "JSON array"
        nvarchar CorrectAnswerHash "SHA256 of answer"
        int Points
        int SortOrder
        nvarchar Explanation
        bit IsActive
    }

    Exams ||--o{ ExamQuestions : "contains"

    %% ───────────────── EXAM SESSIONS (Proctored) ─────────────────
    ExamSessions {
        uniqueidentifier Id PK
        uniqueidentifier DeveloperProfileId FK
        uniqueidentifier ExamId FK
        nvarchar Status "Started | InProgress | Completed | Terminated | Expired"
        datetimeoffset StartedAt
        datetimeoffset FinishedAt
        int ScorePercent
        bit Passed
        nvarchar TerminationReason
        nvarchar IpAddress
        nvarchar UserAgent
        nvarchar WebRtcSessionId
    }

    DeveloperProfiles ||--o{ ExamSessions : "takes"
    Exams ||--o{ ExamSessions : "session of"

    ExamAnswers {
        uniqueidentifier Id PK
        uniqueidentifier ExamSessionId FK
        uniqueidentifier QuestionId FK
        nvarchar SubmittedAnswer
        bit IsCorrect
        int PointsAwarded
        datetimeoffset AnsweredAt
    }

    ExamSessions ||--o{ ExamAnswers : "contains"
    ExamQuestions ||--o{ ExamAnswers : "answered in"

    %% ───────────────── ANTI-CHEAT LOGS ─────────────────
    AntiCheatLogs {
        bigint Id PK
        uniqueidentifier ExamSessionId FK
        nvarchar EventType "TabSwitch | FaceNotDetected | MultipleMonitors | ScreenShareStopped | Snapshot"
        nvarchar Severity "Info | Warning | Critical"
        nvarchar Details "JSON payload"
        nvarchar SnapshotUrl "S3 path, nullable"
        datetimeoffset OccurredAt
    }

    ExamSessions ||--o{ AntiCheatLogs : "monitored by"

    %% ───────────────── LEARNING TRACKS & ROADMAPS ─────────────────
    LearningTracks {
        int Id PK
        nvarchar Name "e.g. Backend Developer, Frontend Developer"
        nvarchar Slug "UK"
        nvarchar Description
        nvarchar IconUrl
        bit IsActive
    }

    TrackSkills {
        int Id PK
        int TrackId FK
        int SkillId FK
        int StageOrder "sequential order within track"
        bit IsMandatory
    }

    LearningTracks ||--o{ TrackSkills : "requires"
    Skills ||--o{ TrackSkills : "part of"

    DeveloperTrackEnrollments {
        uniqueidentifier Id PK
        uniqueidentifier DeveloperProfileId FK
        int TrackId FK
        nvarchar Status "Active | Completed | Paused"
        int ProgressPercent
        datetimeoffset EnrolledAt
        datetimeoffset CompletedAt
    }

    DeveloperProfiles ||--o{ DeveloperTrackEnrollments : "enrolled in"
    LearningTracks ||--o{ DeveloperTrackEnrollments : "enrolled by"

    RoadmapSteps {
        uniqueidentifier Id PK
        uniqueidentifier EnrollmentId FK
        int TrackSkillId FK
        nvarchar Status "Locked | Available | InProgress | Verified"
        int ScorePercent
        uniqueidentifier ExamSessionId FK "nullable"
        datetimeoffset UnlockedAt
        datetimeoffset CompletedAt
    }

    DeveloperTrackEnrollments ||--o{ RoadmapSteps : "generates"
    TrackSkills ||--o{ RoadmapSteps : "maps to"

    %% ─────────────── ROADMAP RESOURCES ───────────────
    RoadmapResources {
        int Id PK
        int TrackSkillId FK
        nvarchar Title
        nvarchar Url
        nvarchar ResourceType "Article | Video | Course | Docs"
        int SortOrder
    }

    TrackSkills ||--o{ RoadmapResources : "has resources"

    %% ───────────────── B2B / MONETIZATION ─────────────────
    CreditPackages {
        int Id PK
        nvarchar Name "e.g. Starter 10, Pro 50, Enterprise 200"
        int Credits
        decimal PriceUsd
        bit IsActive
    }

    CreditTransactions {
        uniqueidentifier Id PK
        uniqueidentifier CompanyProfileId FK
        nvarchar TransactionType "Purchase | Unlock | Refund | AdminGrant"
        int CreditsChange "+N or -N"
        int BalanceAfter
        nvarchar Description
        uniqueidentifier RelatedUnlockId FK "nullable"
        datetimeoffset CreatedAt
    }

    CompanyProfiles ||--o{ CreditTransactions : "has"

    CandidateUnlocks {
        uniqueidentifier Id PK
        uniqueidentifier CompanyProfileId FK
        uniqueidentifier DeveloperProfileId FK
        int CreditsSpent
        datetimeoffset UnlockedAt
    }

    CompanyProfiles ||--o{ CandidateUnlocks : "unlocks"
    DeveloperProfiles ||--o{ CandidateUnlocks : "unlocked by"

    %% ───────────────── MESSAGING (Post-Unlock) ─────────────────
    Conversations {
        uniqueidentifier Id PK
        uniqueidentifier CompanyProfileId FK
        uniqueidentifier DeveloperProfileId FK
        datetimeoffset CreatedAt
        datetimeoffset LastMessageAt
    }

    CompanyProfiles ||--o{ Conversations : "initiates"
    DeveloperProfiles ||--o{ Conversations : "participates"

    Messages {
        uniqueidentifier Id PK
        uniqueidentifier ConversationId FK
        uniqueidentifier SenderUserId FK
        nvarchar Body
        bit IsRead
        datetimeoffset SentAt
    }

    Conversations ||--o{ Messages : "contains"

    %% ───────────────── NOTIFICATIONS ─────────────────
    Notifications {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        nvarchar Type "ExamResult | KycApproved | CreditLow | Message | System"
        nvarchar Title
        nvarchar Body
        nvarchar ActionUrl
        bit IsRead
        datetimeoffset CreatedAt
    }

    AspNetUsers ||--o{ Notifications : "receives"

    %% ───────────────── ADMIN AUDIT LOG ─────────────────
    AdminAuditLogs {
        bigint Id PK
        uniqueidentifier AdminUserId FK
        nvarchar Action
        nvarchar EntityType
        nvarchar EntityId
        nvarchar OldValues "JSON"
        nvarchar NewValues "JSON"
        datetimeoffset PerformedAt
    }

    AspNetUsers ||--o{ AdminAuditLogs : "performed by"
```

---

## 1.3 Table Inventory & Relationship Summary

### Identity & Access (ASP.NET Core Identity)

| Table | Purpose | Key Relationships |
|---|---|---|
| `AspNetUsers` | Authentication record (email, password hash, 2FA) | 1:M → UserRoles, 1:1 → DeveloperProfiles, 1:1 → CompanyProfiles |
| `AspNetRoles` | Roles: `Developer`, `HR`, `Admin` | 1:M → UserRoles |
| `AspNetUserRoles` | Join table (M:N) | FK → Users, FK → Roles |

> [!IMPORTANT]
> **Identity Separation Pattern**: `AspNetUsers` holds *only* auth data. All domain-specific PII and business attributes are pushed to `DeveloperProfiles` or `CompanyProfiles`. This means:
> - A user with the `Developer` role has a `DeveloperProfiles` row.
> - A user with the `HR` role has a `CompanyProfiles` row.
> - An `Admin` may have neither (pure system account).
> - The blind hiring filter simply *never joins* `DeveloperProfiles` PII columns when serving HR search results.

---

### Developer Domain

| Table | Purpose | Key Relationships |
|---|---|---|
| `DeveloperProfiles` | PII + public profile data (candidate number) | 1:1 ← User, 1:M → DeveloperSkills, ExamSessions, Enrollments |
| `DeveloperSkills` | M:N join between developers and skills with verification state | FK → DeveloperProfiles, FK → Skills |
| `DeveloperTrackEnrollments` | Developer's enrollment into a learning track | FK → DeveloperProfiles, FK → LearningTracks |
| `RoadmapSteps` | Auto-generated steps for each enrollment based on missing skills | FK → Enrollment, FK → TrackSkills |

---

### Company / HR Domain

| Table | Purpose | Key Relationships |
|---|---|---|
| `CompanyProfiles` | Company info + KYC status + credit balance | 1:1 ← User, 1:M → CreditTransactions, CandidateUnlocks |
| `CandidateUnlocks` | Record of which developer was revealed to which company | FK → CompanyProfiles, FK → DeveloperProfiles |

---

### Skills & Learning Catalog

| Table | Purpose | Key Relationships |
|---|---|---|
| `SkillCategories` | Top-level grouping (Backend, Frontend, DevOps, etc.) | 1:M → Skills |
| `Skills` | Individual technology/skill (C#, React, Docker) | 1:M → Exams, DeveloperSkills, TrackSkills |
| `LearningTracks` | Named track (e.g., "Backend Developer") | 1:M → TrackSkills, Enrollments |
| `TrackSkills` | Ordered list of skills within a track | FK → Track, FK → Skill |
| `RoadmapResources` | Curated learning materials per track skill | FK → TrackSkills |

---

### Exam Engine & Anti-Cheat

| Table | Purpose | Key Relationships |
|---|---|---|
| `Exams` | Exam definition per skill (duration, passing %, difficulty) | FK → Skills, 1:M → ExamQuestions, ExamSessions |
| `ExamQuestions` | Question bank (MCQ, code challenges) | FK → Exams |
| `ExamSessions` | One proctored attempt (immutable record) | FK → DeveloperProfiles, FK → Exams, 1:M → ExamAnswers, AntiCheatLogs |
| `ExamAnswers` | Developer's submitted answers per question | FK → ExamSession, FK → ExamQuestion |
| `AntiCheatLogs` | Append-only log of proctoring events (tab switches, face detection, snapshots) | FK → ExamSessions |

---

### B2B Monetization

| Table | Purpose | Key Relationships |
|---|---|---|
| `CreditPackages` | Purchasable credit bundles (pricing catalog) | Standalone |
| `CreditTransactions` | Ledger of all credit changes (purchases, unlocks, refunds) | FK → CompanyProfiles |
| `CandidateUnlocks` | Links a company to an unlocked developer profile | FK → Company, FK → Developer |
| `Conversations` | Post-unlock messaging channel | FK → Company, FK → Developer |
| `Messages` | Individual messages within a conversation | FK → Conversations |

---

### System Tables

| Table | Purpose |
|---|---|
| `Notifications` | In-app notifications for all user types |
| `AdminAuditLogs` | Immutable audit trail for all admin actions (KYC review, credit grants, bans) |

---

## 1.4 Key Indexes & Constraints

```sql
-- Critical unique constraints
ALTER TABLE DeveloperProfiles ADD CONSTRAINT UK_DevProfile_UserId UNIQUE (UserId);
ALTER TABLE DeveloperProfiles ADD CONSTRAINT UK_DevProfile_CandidateNumber UNIQUE (CandidateNumber);
ALTER TABLE CompanyProfiles   ADD CONSTRAINT UK_CompProfile_UserId UNIQUE (UserId);
ALTER TABLE Skills            ADD CONSTRAINT UK_Skills_Slug UNIQUE (Slug);

-- Composite unique: a developer can only claim a skill once
ALTER TABLE DeveloperSkills ADD CONSTRAINT UK_DevSkill UNIQUE (DeveloperProfileId, SkillId);

-- Composite unique: a company can only unlock a developer once
ALTER TABLE CandidateUnlocks ADD CONSTRAINT UK_Unlock UNIQUE (CompanyProfileId, DeveloperProfileId);

-- Performance indexes for HR search
CREATE INDEX IX_DevSkills_SkillVerified ON DeveloperSkills (SkillId, VerificationStatus) INCLUDE (DeveloperProfileId, BestScore);
CREATE INDEX IX_ExamSession_DevExam     ON ExamSessions (DeveloperProfileId, ExamId, Status);
CREATE INDEX IX_AntiCheat_Session       ON AntiCheatLogs (ExamSessionId, OccurredAt);
CREATE INDEX IX_Company_KycStatus       ON CompanyProfiles (KycStatus);
CREATE INDEX IX_Notifications_User      ON Notifications (UserId, IsRead, CreatedAt DESC);
```

---

## 1.5 Redis Data Structures (Complementary)

| Key Pattern | Type | TTL | Purpose |
|---|---|---|---|
| `exam:session:{sessionId}` | Hash | ExamDuration + 5m | Active exam state: current question index, remaining seconds, answer buffer |
| `exam:lock:{devId}:{examId}` | String | 30m | Prevents concurrent exam sessions for the same developer/exam |
| `anticheat:violations:{sessionId}` | Sorted Set | ExamDuration + 5m | Real-time violation counter (score = timestamp) |
| `search:cache:{filterHash}` | String (JSON) | 5m | Cached HR search results |
| `user:tokens:{userId}` | Set | JWT lifetime | Active refresh token tracking for revocation |
