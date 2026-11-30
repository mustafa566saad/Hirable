# معمارية النظام وقابلية التوسع (System Architecture)

> هذه الوثيقة تلخّص المعمارية المعتمدة في المشروع وتربطها باستراتيجية الإطلاق الجديدة (V1 ثم V2 ثم V3). للتفاصيل التقنية الكاملة، راجع الوثيقة الأصلية: [02_system_architecture_docs.md](../../02_system_architecture_docs.md).

---

## 1. النمط المعماري: Modular Monolith + Clean Architecture

تم اختيار **Modular Monolith** مع **Clean Architecture** لأن هذا النمط يحقق التوازن المطلوب لمطور واحد يريد سرعة إطلاق V1 دون التضحية بقابلية التوسع في V2 و V3:

- **وحدة نشر واحدة (Single Deployable Unit):** تسهل التشغيل والاختبار والمراقبة لمطور واحد.
- **عزل واضح للموديولات (Vertical Modules):** كل مجال (`Auth`, `Catalog`, `Tracks`, `Roadmaps`, `Developers`, `Exams`, `Credits`, `Search`, `Messaging`) معزول بحدود واضحة.
- **فصل الطبقات (Dependency Rule):**
  1. `Hirable` (API Layer): الـ Controllers، الـ Middleware، الـ Filters، و SignalR Hubs.
  2. `Hirable.Application` (Application Layer): حالات الاستخدام (Commands / Queries)، الـ DTOs، والواجهات (Interfaces / Ports).
  3. `Hirable.Core` (Domain Layer): الكيانات (Entities)، الـ Enums، و Value Objects بدون أي اعتماد خارجي.
  4. `Hirable.EF` (Persistence Layer): إعدادات DbContext والمستودعات (Repositories).
  5. `Hirable.Infrastructure` (External Services): خدمات البريد، التخزين (S3)، الطوابير (SQS)، الكاش (Redis)، والدفع (Stripe).

---

## 2. كيف تخدم المعمارية خطة التوسع (V1 → V2 → V3)؟

- **في V1:** نفعّل فقط نقاط النهاية (Endpoints) والموديولات الخاصة بالمتعلم (`Auth`, `Catalog`, `Tracks`, `Roadmaps`, `Developers`, `Exams` + وحدة `MockInterview` الجديدة)، ونبقي موديولات الشركات معطلة أو مخفية عن الواجهة دون حذف بنيتها المعمارية.
- **في V2:** عند تفعيل بوابة الشركات، تكون موديولات `Company` و `Credits` و `Search` و `Messaging` معزولة وجاهزة للعمل على نفس قاعدة البيانات أو استخراجها لاحقاً إذا زاد الحمل.
- **في V3:** توسيع التصنيفات (`Catalog` / `SkillCategories`) والمسارات (`Tracks`) ليشمل مجالات غير برمجية يتم عبر البيانات والواجهات المجردة دون تغيير نواة النظام.

---

## روابط متصلة

- [الوثيقة المعمارية التفصيلية الأصلية](../../02_system_architecture_docs.md)
- [ADR-001: إطلاق V1 للمتعلمين أولاً مع Modular Monolith](../decisions/ADR-001-v1-b2c-first-modular-monolith.md)
- [خريطة الموديولات والكود](../modules/modules-overview.md)
