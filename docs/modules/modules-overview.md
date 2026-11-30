# خريطة موديولات الكود الحالية (Modules Overview)

يستعرض هذا الملف الهيكل الفعلي لمشاريع الحل في [Hirable.slnx](../../Hirable.slnx) ويربط كل موديول بمكانه في خطة الإطلاق (V1 مقابل V2).

---

## 1. مشاريع الحل (Solution Projects)

| المشروع | الطبقة (Layer) | المسؤولية |
|---|---|---|
| `Hirable` | API Layer | نقاط النهاية (`Controllers`)، الـ `Middleware`، الـ `Filters`، الـ `Hubs`، ونقطة التشغيل `Program.cs` |
| `Hirable.Application` | Application Layer | حالات الاستخدام (`Commands` / `Queries`)، الـ `Dtos`، والواجهات المشتركة (`Common/Interfaces`) |
| `Hirable.Core` | Domain Layer | الكيانات (`Entities`)، التعدادات (`Enums`)، و Value Objects (مثل `CandidateNumber`) |
| `Hirable.EF` | Persistence Layer | `DbContext`، إعدادات الجداول، الترحيلات، والمستودعات (`Repositories`) |
| `Hirable.Infrastructure` | Infrastructure Layer | تكاملات الخدمات الخارجية: `Auth`, `Cache` (Redis), `Email` (SES/Dev), `Payment` (Stripe), `Queue` (SQS), `Storage` (S3) |
| `tests/*` | Testing | مشاريع الاختبارات: `Hirable.UnitTests`, `Hirable.IntegrationTests`, `Hirable.E2E` |

---

## 2. تصنيف الموديولات والـ Controllers الحالية

### موديولات أساسية في V1 (المتعلم والمينتور)
- **المصادقة والهوية (`Auth`):**
  - `Controllers/Auth/AuthController.cs` و `Hirable.Application/Auth/`
- **التصنيفات والمهارات (`Catalog`):**
  - `Controllers/Developer/SkillCategoriesController.cs` و `SkillsController.cs` و `Hirable.Application/Catalog/`
- **المسارات وخرائط التعلم (`Tracks` & `Roadmaps`):**
  - `Controllers/Developer/LearningTracksController.cs` و `RoadmapController.cs`
  - `Hirable.Application/Tracks/` و `Hirable.Application/Roadmaps/`
- **ملف المطور (`Developers`):**
  - `Controllers/Developer/ProfileController.cs` و `Hirable.Application/Developers/`
- **الامتحانات (`Exams`):**
  - `Controllers/Exam/ExamController.cs` و `ExamSessionController.cs`
  - `Hirable.Application/Exams/`
- *(مخطط لإضافته في V1)* **المقابلات التجريبية بالذكاء الاصطناعي (`MockInterviews`):**
  - موديول جديد يتبع نفس نمط Clean Architecture لتقديم المقابلات التجريبية وتقييم المستوى.

### موديولات مؤجلة إلى V2 (الشركات والمراقبة المتقدمة)
- **الشركات والبحث والرصيد (`Company` / `Credits` / `Search`):**
  - `Controllers/Company/KycController.cs`, `SearchController.cs`, `CreditController.cs`
  - `Hirable.Application/Credits/` و `Hirable.Application/Search/`
  - `Middleware/BlindHiringMiddleware.cs` و `Filters/KycApprovedFilter.cs`
- **الإدارة والمراجعة (`Admin`):**
  - `Controllers/Admin/KycReviewController.cs`, `AuditController.cs`
- **المحادثات (`Messaging`):**
  - `Controllers/Messaging/ConversationController.cs`
- **المراقبة الحية للامتحانات (`Proctoring`):**
  - `Hubs/ExamProctorHub.cs`

---

## روابط متصلة

- [النظرة العامة وفهرس التوثيق](../README.md)
- [معمارية النظام](../architecture/system-architecture.md)
- [مواصفات ومتطلبات V1](../specs/v1-mentor-mvp-spec.md)
