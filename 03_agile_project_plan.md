# Deliverable 3 — Full Agile Project Plan & Roadmap

---

## 3.0 Assumptions

| Parameter | Value |
|---|---|
| Team size | **4 developers** (2 backend C#, 1 frontend React/Angular, 1 full-stack) + 1 part-time QA |
| Sprint duration | **2 weeks** |
| Work capacity | ~8 story points per dev per sprint (32 pts/sprint) |
| Total timeline | **~20 weeks (10 sprints)** to MVP launch |
| Methodology | Scrum with 2-week sprints, sprint reviews, and retrospectives |

---

## 3.1 Phase Overview & Timeline

```mermaid
gantt
    title Hirable — MVP Development Roadmap
    dateFormat  YYYY-MM-DD
    axisFormat  %b %d

    section Phase 0 - Foundation
    DevOps & Project Setup           :p0, 2026-09-14, 2w

    section Phase 1 - Auth & Profiles
    Auth, Registration & KYC         :p1a, after p0, 2w
    Developer & Company Profiles     :p1b, after p1a, 2w

    section Phase 2 - Exam Engine
    Exam CRUD & Question Bank        :p2a, after p1b, 2w
    Proctoring & Anti-Cheat          :p2b, after p2a, 2w

    section Phase 3 - Roadmaps
    Learning Tracks & Roadmap Gen    :p3, after p2b, 2w

    section Phase 4 - B2B & Monetization
    Blind Search & Credit System     :p4, after p3, 2w

    section Phase 5 - Polish & Launch
    Security, Testing & Launch Prep  :p5, after p4, 2w

    section Milestones
    Alpha (Internal Testing)         :milestone, after p2b, 0d
    Beta (Closed Pilot)              :milestone, after p4, 0d
    MVP Launch                       :milestone, after p5, 0d
```

---

## 3.2 Detailed Phase Breakdown

---

### Phase 0 — Foundation & DevOps Setup
**Duration:** Sprint 1 (Weeks 1–2)  
**Goal:** Production-grade project scaffolding, CI/CD, and infrastructure ready.

| # | Feature / Task | Owner | Points |
|---|---|---|---|
| 0.1 | Create `Hirable.Application` and `Hirable.Infrastructure` projects, configure dependency graph | Backend | 3 |
| 0.2 | Set up `ApplicationDbContext` with ASP.NET Core Identity tables, initial EF migration | Backend | 5 |
| 0.3 | Docker Compose: SQL Server + Redis + API containers | Full-stack | 3 |
| 0.4 | CI/CD pipeline: Build → Test → Docker push (GitHub Actions or Azure DevOps) | Full-stack | 5 |
| 0.5 | AWS S3 bucket setup + IAM roles for snapshot storage | Full-stack | 3 |
| 0.6 | AWS SQS queues setup (exam-results, kyc-review, notifications) | Backend | 3 |
| 0.7 | Redis connection + `ICacheService` interface & implementation | Backend | 3 |
| 0.8 | Global exception handling middleware, request logging, health checks | Backend | 3 |
| 0.9 | Frontend project scaffolding (React/Angular + Router + Auth context) | Frontend | 5 |

**Sprint 1 Total: ~33 pts**

> **Milestone: "Green Pipeline"** — Solution builds, tests pass, Docker runs locally, CI/CD deploys to staging.

---

### Phase 1 — Core Authentication, KYC & Profiles
**Duration:** Sprints 2–3 (Weeks 3–6)  
**Goal:** Users can register, login, and build their profiles. HR submits KYC.

#### Sprint 2 — Auth & Registration

| # | Feature | Owner | Points |
|---|---|---|---|
| 1.1 | **Developer Registration**: POST /api/auth/register/developer (email, password, basic info) | Backend | 5 |
| 1.2 | **Company Registration**: POST /api/auth/register/company (email, password, company info + KYC docs upload to S3) | Backend | 5 |
| 1.3 | **Login & JWT**: POST /api/auth/login → Access + Refresh tokens, Redis token storage | Backend | 5 |
| 1.4 | **Token Refresh & Logout**: POST /api/auth/refresh, POST /api/auth/logout (revoke in Redis) | Backend | 3 |
| 1.5 | **Email Verification**: Send verification email via SES, confirm endpoint | Backend | 3 |
| 1.6 | **RBAC Policies**: Configure Developer, HR, ApprovedHR, Admin policies | Backend | 3 |
| 1.7 | Frontend: Registration flows (developer + company forms), login page, token management | Frontend | 8 |

**Sprint 2 Total: ~32 pts**

#### Sprint 3 — Profiles & KYC Admin

| # | Feature | Owner | Points |
|---|---|---|---|
| 1.8 | **Developer Profile CRUD**: GET/PUT /api/profile/developer (name, bio, experience, links) | Backend | 5 |
| 1.9 | **CandidateNumber generation**: Auto-assign GUID on profile creation, immutable | Backend | 2 |
| 1.10 | **Company Profile CRUD**: GET/PUT /api/profile/company | Backend | 3 |
| 1.11 | **Admin KYC Review Panel**: GET /api/admin/kyc/pending, POST /api/admin/kyc/review/{id} (approve/reject) | Backend | 5 |
| 1.12 | **KYC Status Notifications**: Enqueue SQS notification on KYC status change | Backend | 3 |
| 1.13 | **Admin Audit Logging**: Log all admin actions to AdminAuditLogs | Backend | 3 |
| 1.14 | Frontend: Developer profile page, company profile page, admin KYC review dashboard | Frontend | 8 |
| 1.15 | Frontend: Notification bell (WebSocket or polling) | Frontend | 3 |

**Sprint 3 Total: ~32 pts**

> **Milestone: "Identity Complete"** — All user types can register, login, manage profiles. HR can submit KYC, admin can approve/reject. Roles enforced at API level.

---

### Phase 2 — Exam Engine & Anti-Cheat System
**Duration:** Sprints 4–5 (Weeks 7–10)  
**Goal:** Developers can take proctored exams. Anti-cheat system monitors and enforces integrity.

#### Sprint 4 — Exam CRUD & Question Bank

| # | Feature | Owner | Points |
|---|---|---|---|
| 2.1 | **Skills Catalog API**: CRUD for SkillCategories + Skills (admin-only for write) | Backend | 5 |
| 2.2 | **Exam CRUD**: Admin creates exams linked to skills, sets duration, passing % | Backend | 5 |
| 2.3 | **Question Bank**: Admin CRUD for ExamQuestions (MCQ, code challenge), answer hashing | Backend | 5 |
| 2.4 | **Start Exam Session**: POST /api/exam-sessions → validates no active session, creates ExamSession, sets Redis lock, returns randomized questions | Backend | 8 |
| 2.5 | **Submit Answer**: POST /api/exam-sessions/{id}/answers → validate session active, record answer | Backend | 3 |
| 2.6 | **Finish Exam**: POST /api/exam-sessions/{id}/finish → grade, update DeveloperSkill verification | Backend | 5 |
| 2.7 | Frontend: Skills catalog browse page, exam info/start page | Frontend | 5 |

**Sprint 4 Total: ~36 pts** (stretch sprint — reduce 2.4 scope if needed)

#### Sprint 5 — Proctoring & Anti-Cheat

| # | Feature | Owner | Points |
|---|---|---|---|
| 2.8 | **SignalR ExamProctorHub**: Connection management, violation reporting, session termination push | Backend | 8 |
| 2.9 | **Snapshot Upload**: POST /api/exam-sessions/{id}/snapshot → S3 upload, AntiCheatLog entry | Backend | 5 |
| 2.10 | **Anti-cheat Rules Engine**: Tab switch = terminate, face detection escalation, violation counter in Redis | Backend | 5 |
| 2.11 | **Exam Timer (server-side)**: Background service checks for expired sessions, auto-terminates | Backend | 3 |
| 2.12 | Frontend: Full exam-taking UI (question navigator, timer, answer submission) | Frontend | 8 |
| 2.13 | Frontend: WebRTC camera + screen share initialization, 30s snapshot capture loop | Frontend | 5 |
| 2.14 | Frontend: Page Visibility API listener → SignalR violation report | Frontend | 3 |
| 2.15 | Frontend: Exam result page (score, pass/fail, verified badge) | Frontend | 3 |

**Sprint 5 Total: ~40 pts** (heaviest sprint — consider overflow into Sprint 6)

> [!WARNING]
> Sprint 5 is the highest-risk sprint. The WebRTC + SignalR + anti-cheat integration requires extensive cross-stack coordination. Budget 2-3 extra days for integration testing.

> **Milestone: "Alpha Ready"** — Core exam flow works end-to-end with proctoring. Internal team can take mock exams.

---

### Phase 3 — Learning Tracks & Roadmap Generation
**Duration:** Sprint 6 (Weeks 11–12)  
**Goal:** Developers select tracks, system generates personalized roadmaps, verified skills unlock steps.

| # | Feature | Owner | Points |
|---|---|---|---|
| 3.1 | **Learning Tracks CRUD** (admin): Create tracks, assign skills in order, mark mandatory/optional | Backend | 5 |
| 3.2 | **Roadmap Resources CRUD** (admin): Attach learning materials to each track skill | Backend | 3 |
| 3.3 | **Enroll in Track**: POST /api/roadmap/enroll → creates DeveloperTrackEnrollment + generates RoadmapSteps based on missing (unverified) skills | Backend | 8 |
| 3.4 | **Roadmap Progression Logic**: Skills already verified → auto-mark Verified. Unverified → status Locked/Available based on sequence. After passing exam → unlock next step | Backend | 5 |
| 3.5 | **Progress Calculation**: Trigger on exam completion → recalculate enrollment ProgressPercent | Backend | 3 |
| 3.6 | Frontend: Track catalog page, enrollment flow | Frontend | 5 |
| 3.7 | Frontend: Roadmap visualization (step-by-step progress, resources, "Take Exam" CTA for each step) | Frontend | 8 |

**Sprint 6 Total: ~37 pts**

> **Milestone: "Learning Loop Complete"** — Developers can enroll in tracks, see their personalized roadmap, study resources, take exams to progress, and see their verified profile grow.

---

### Phase 4 — B2B: Blind Search, Credits & Monetization
**Duration:** Sprint 7–8 (Weeks 13–16)  
**Goal:** HR can search, filter, purchase credits, unlock candidates, and message them.

#### Sprint 7 — Search & Credits

| # | Feature | Owner | Points |
|---|---|---|---|
| 4.1 | **Blind Candidate Search API**: GET /api/search/candidates?skills=C#,Docker&minScore=80&country=US → returns BlindCandidateDtos (no PII) | Backend | 8 |
| 4.2 | **Search Caching**: Hash filter params → cache results in Redis (5 min TTL) | Backend | 3 |
| 4.3 | **Credit Packages CRUD** (admin): Define purchasable credit bundles | Backend | 3 |
| 4.4 | **Purchase Credits**: POST /api/credits/purchase → Stripe Checkout Session → webhook → credit CompanyProfile.CreditBalance | Backend | 8 |
| 4.5 | **Stripe Webhook Handler**: Verify signature, process payment_intent.succeeded, create CreditTransaction | Backend | 5 |
| 4.6 | Frontend: HR search dashboard (filters: skills multi-select, score range, country, experience) | Frontend | 8 |
| 4.7 | Frontend: Credit balance display, purchase flow (Stripe Checkout redirect) | Frontend | 3 |

**Sprint 7 Total: ~38 pts**

#### Sprint 8 — Unlock & Messaging

| # | Feature | Owner | Points |
|---|---|---|---|
| 4.8 | **Unlock Candidate**: POST /api/credits/unlock/{candidateNumber} → deduct credit, create CandidateUnlock, return full PII | Backend | 5 |
| 4.9 | **BlindHiringMiddleware**: Response filter that strips PII fields for HR role unless unlock exists | Backend | 5 |
| 4.10 | **Conversation & Messaging API**: POST /api/conversations (create), GET /api/conversations, POST /api/conversations/{id}/messages, GET messages | Backend | 5 |
| 4.11 | **Message Notifications**: Real-time via SignalR, fallback email notification for offline users | Backend | 3 |
| 4.12 | Frontend: Candidate detail modal (blind view with "Unlock" button) | Frontend | 5 |
| 4.13 | Frontend: Unlocked profile view (full details revealed) | Frontend | 3 |
| 4.14 | Frontend: Messaging inbox and conversation thread UI | Frontend | 5 |

**Sprint 8 Total: ~31 pts**

> **Milestone: "Beta Ready"** — Full B2B flow works. HR can search blind candidates, purchase credits, unlock profiles, and message developers. Ready for closed pilot with 2-3 partner companies.

---

### Phase 5 — Polish, Security Hardening & Launch
**Duration:** Sprint 9–10 (Weeks 17–20)  
**Goal:** Production-grade security, performance optimization, and launch preparation.

#### Sprint 9 — Security & Performance

| # | Feature | Owner | Points |
|---|---|---|---|
| 5.1 | **Rate Limiting**: Apply per-endpoint rate limits (exam start: 3/hour, search: 30/min, auth: 5/min) | Backend | 3 |
| 5.2 | **Input Validation & Sanitization**: FluentValidation on all commands, XSS/SQL injection protection review | Backend | 5 |
| 5.3 | **CORS hardening**: Restrict origins to production domain | Backend | 1 |
| 5.4 | **Data Encryption**: Encrypt PII columns at rest (SQL Server TDE or column-level) | Backend | 3 |
| 5.5 | **Penetration Testing**: Focused on blind hiring bypass, exam cheating vectors, credit manipulation | All | 8 |
| 5.6 | **Performance**: N+1 query audit, add Redis caching for skill catalog, optimize search query with proper indexes | Backend | 5 |
| 5.7 | **S3 Snapshot Cleanup Job**: Scheduled SQS job to delete snapshots older than 90 days | Backend | 3 |
| 5.8 | Frontend: Performance audit (lazy loading, code splitting, lighthouse score) | Frontend | 5 |

**Sprint 9 Total: ~33 pts**

#### Sprint 10 — Final QA & Launch

| # | Feature | Owner | Points |
|---|---|---|---|
| 5.9 | **Integration Test Suite**: Cover critical paths (registration → exam → verify → search → unlock) | Backend | 8 |
| 5.10 | **E2E Test Suite**: Cypress/Playwright for key user flows | Frontend | 5 |
| 5.11 | **Admin Dashboard Polish**: KYC queue stats, exam analytics, credit revenue summary | Full-stack | 5 |
| 5.12 | **Landing Page & Marketing Site** | Frontend | 5 |
| 5.13 | **API Documentation**: OpenAPI/Swagger complete with examples | Backend | 3 |
| 5.14 | **Monitoring & Alerting**: CloudWatch dashboards, error rate alerts, SQS dead-letter queue alerts | Full-stack | 3 |
| 5.15 | **Production Deployment**: Terraform/CDK for AWS infra, DNS, SSL, production Docker images | Full-stack | 5 |
| 5.16 | **UAT with pilot companies**: 2-3 companies test the full HR flow | All | — |

**Sprint 10 Total: ~34 pts**

> **Milestone: "MVP Launch"** — Production deployment live. Developers can register, take proctored exams, build verified profiles, and follow learning roadmaps. HR companies can search blind profiles, purchase credits, unlock candidates, and message them.

---

## 3.3 Risk Register

| Risk | Impact | Probability | Mitigation |
|---|---|---|---|
| WebRTC browser compatibility issues | High | Medium | Test on Chrome, Firefox, Edge early in Sprint 5. Safari WebRTC has known quirks — consider excluding or limiting. |
| Exam cheating vectors not covered | High | Medium | Start with strict rules (tab switch = terminate). Add face detection as enhancement. Plan for admin review queue. |
| Stripe integration delays | Medium | Low | Use Stripe test mode from Sprint 7 day 1. Have credit manual-grant admin endpoint as fallback. |
| KYC verification bottleneck | Medium | Medium | Implement admin notification queue. If volume grows, integrate third-party KYC API (Veriff, Persona). |
| Sprint 5 overrun (anti-cheat complexity) | High | High | Have Sprint 6 as buffer. Front-load SignalR hub work. Defer face detection to post-MVP if needed. |

---

## 3.4 Post-MVP Roadmap (V1.1+)

| Feature | Phase | Description |
|---|---|---|
| AI Proctoring | V1.1 | ML-based face detection, gaze tracking, audio anomaly detection |
| Code Challenge Sandbox | V1.1 | In-browser IDE for live coding exams (Monaco editor + Docker sandbox) |
| Company Dashboard Analytics | V1.1 | Hiring funnel metrics, skill gap reports across unlocked candidates |
| Mobile App | V1.2 | React Native / Flutter app for developers to study roadmaps on-the-go |
| Multi-language Exams | V1.2 | Exam localization (Arabic, Turkish, etc.) |
| Team Plans | V1.2 | Company-wide credit pools, team member management, SSO |
| Public API | V2.0 | Allow ATS (Applicant Tracking Systems) to integrate with Hirable's verified skill data |
| Skill Endorsements | V2.0 | Verified developers can endorse each other's practical skills (peer validation layer) |
