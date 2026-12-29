# GymCore AI — Four-Day Implementation Plan

> **For agentic workers:** Execute only the current day-level task and its subtasks in numerical order. Do not begin the next day until the user approves it. Each subtask ends with verification, review, progress entry, commit, and push when its acceptance criteria pass.

**Goal:** Deliver GymCore AI against the approved design and four-day schedule.

**Architecture:** Clean Architecture + Modular Monolith, four projects and one PostgreSQL database. Preserve the approved boundaries and contracts.

**Tech Stack:** Visual Studio 2026, C#/.NET 10, DevExpress WinForms, PostgreSQL, EF Core/Npgsql 10, Gemini Developer API, xUnit, GitHub.

**Spec:** `docs/superpowers/specs/2026-12-11-gymcore-ai-design.md` (Approved v1.1, visual update 14.12.2026); `docs/design/APPROVAL-AND-REFERENCES.md`; `docs/design/ER-DIAGRAM.md`.

> **Post-plan UI decision (14.12.2026, source sync 22.12.2026):** The user approved replacing Sport Black & Orange with a light UI, then supplied the purple Ironpulse reference. Current sources use light gray `#F5F6FA`, white surfaces and purple `#604AE1`. The four-day schedule, architecture, technology, features and data rules remain unchanged. See the follow-up UI refresh plan for the implementation.

**Takvim:** 11–14.12.2026. Günlük süreler tahmindir, kapasite ve kurulum doğrulanmadan garanti değildir. Her gün yalnızca o günün ana görevi yürütülür. Gün sonunda kabul kapısı ve PROGRESS.md tamamlanır; sonra durulur ve sonraki gün için kullanıcı onayı beklenir. Core bitmeden bonus yok.

## Daily execution protocol

Her günlük ana görev için alt görevleri incele; sayısal sırayla çalıştır; uygun derleme/testleri yap; kodu ve mimariyi denetle; hataları düzelt; başarılı ve doğrulanmış her alt görevi commit edip push et; günlük kabul kapısını doğrula; `docs/verification/PROGRESS.md` dosyasını güncelle; ayrıntılı gün sonu raporu sun; sonraki güne geçmeden durup kullanıcı onayı bekle. Engelli bir bağımlılık yalnızca ona bağlı işleri durdurabilir; bağımsız alt görevler sırayla sürdürülebilir. Eksik veya test edilmemiş işi tamamlandı gösterme. Yazılım kurmadan ya da Windows/Visual Studio/PostgreSQL ayarlarını değiştirmeden önce izin al.

Repository: `GymCore-AI`, public, default branch `main`. Use Conventional Commits. Release target: `v1.0.0`.

## Global constraints

- `net10.0` core/test, `net10.0-windows` UI; Visual Studio ve DevExpress uyumlu kesin yamaları T01.1'de doğrula; sessiz teknoloji değişimi yok.
- PostgreSQL tek şube/tek operatör; para TRY decimal/numeric(12,2), zaman UTC, salon günü Europe/Istanbul; `DateOnly` üyelik takvimi. Üyelik exclusive end. Tasarım §6 ve §7 normatif.
- FR-01–08 ve gerçek Gemini zorunlu; Excel export, rapor, yedekleme yalnız çekirdek yeşil ve zaman varsa; login, turnike, dondurma, SMS, çok şube kapsam dışı.
- UI Türkçe, `.resx` kaynakları; İngilizce C# ve DB isimleri. Güncel açık gri-mor palet `ThemeManager.cs` ve `UI-REFRESH.md` içinde; SDS-001 §9 önceki beyaz-mavi kararı ve son ek güncel mor kararı kaydeder; sidebar. Sade DevExpress kontrolleri ve Grid DTO binding.
- Parola, API anahtarı, bağlantı dizesi, NuGet feed key, lisans ve gerçek üye verileri GitHub'a konmaz. Ayrı test DB. Git geçmişi gerçek işlemleri yansıtır; başarısız testi başarı diye gösterme. Paket sürümlerini pinle, restore doğrula.
- İş kuralları formda bulunmaz. Her yazma aynı scoped DbContext/transaction; üye satırını kilitle, gerekirse sonra paket. Bağımlılıklar `Presentation → Application → Domain`, `Infrastructure → Application, Domain`, yalnız composition root'ta `Presentation → Infrastructure`. Singleton DbContext yok.
- Yeni karmaşık framework, event bus, MediatR, generic repository, microservice yok. Kullanıcının kendi öğrenmesi ve bireysel akademik dürüstlük önemli; AI yardımını raporda açıkla.

## Review focus — kritik sınır durumları

1. İstanbul gün sınırı ve exclusive end: T01.3/T02.3/T03.2, 11 Aralık + 30 gün → 10 Ocak exclusive; 9 Ocak geçerli, 10 Ocak geçersiz.
2. Aynı üye için yarışan satış/ödeme/giriş: T02.1/T02.3/T02.4/T02.5, iki ayrı DB connection, biri reddedilir; hiçbir fazla ödeme/çakışma yok.
3. FK geçmişi ve paket fiyat değişimi: T01.4/T02.2/T02.3, fiziksel silme reddi, snapshot korunur.
4. Gemini boş veri, yanlış yetki, 429, bozuk JSON, cancellation ve gizli veri: T01.2/T03.3; hata görünür, UI/CRUD çalışır, gönderim toplu veriden ibaret.
5. Temiz klon, yanlış DB hedefi, UI DPI ve Türkçe para: T01.4/T03.1/T04.1; test DB guard, 1280×720/DPI, yeniden açmada veri korunması, anahtarsız demo dışında AI hata durumu.

## File map / sözleşmeler

Repo kökü `GymCore.sln` (SDK varsayılan .slnx üretirse `dotnet new sln --format sln` ile açıkça .sln kullan). `Directory.Build.props`, `Directory.Packages.props`, `.gitignore`, `.editorconfig`, `.config/dotnet-tools.json`, `README.md`, `AGENTS.md`.

| Proje | Dosyalar / sorumluluk |
|---|---|
| `src/GymCore.Domain` | `Members/Member.cs`, `Memberships/MembershipPlan.cs`, `Memberships/Membership.cs`, `Payments/Payment.cs`, `Payments/PaymentMethod.cs`, `Attendance/CheckIn.cs`, `Common/DomainException.cs` |
| `src/GymCore.Application` | `Abstractions/IClock.cs`, `IUnitOfWork.cs`, `IMemberRepository.cs`, `IPlanRepository.cs`, `IMembershipRepository.cs`, `IPaymentRepository.cs`, `IAttendanceRepository.cs`, `IStatisticsQuery.cs`, `IBusinessAnalyst.cs` (her biri `Abstractions/` altında); `Members/MemberService.cs`, `Members/MemberDtos.cs`, `Memberships/PlanService.cs`, `Memberships/PlanDtos.cs`, `Memberships/MembershipService.cs`, `Memberships/MembershipDtos.cs`, `Payments/PaymentService.cs`, `Payments/PaymentDtos.cs`, `Attendance/AttendanceService.cs`, `Attendance/AttendanceDtos.cs`, `Dashboard/DashboardService.cs`, `Dashboard/DashboardDto.cs`, `Analytics/BusinessAnalysisService.cs`, `Analytics/BusinessAnalysisDtos.cs` |
| `src/GymCore.Infrastructure` | `Persistence/GymCoreDbContext.cs`, `Persistence/Configurations/{Member,MembershipPlan,Membership,Payment,CheckIn}Configuration.cs`, `Persistence/Migrations/`, `Persistence/DesignTimeDbContextFactory.cs`, `Persistence/Repositories/Ef{Member,Plan,Membership,Payment,Attendance}Repository.cs`, `Persistence/EfUnitOfWork.cs`, `Persistence/EfStatisticsQuery.cs`, `Persistence/DemoSeeder.cs`, `AI/GeminiBusinessAnalyst.cs`, `AI/GeminiOptions.cs`, `SystemClock.cs`, `DependencyInjection.cs` |
| `src/GymCore.Presentation` | `Program.cs`, `MainForm.cs` (+ designer/resx gerekiyorsa), `Theme/ThemeManager.cs`, `Resources/Strings.resx`, `Common/UiErrorPresenter.cs`, `Common/UiOperation.cs`, `Modules/{Members/MemberView,Plans/PlanView,Memberships/MembershipView,Payments/PaymentView,Attendance/AttendanceView,Dashboard/DashboardView,Analytics/AnalyticsView}.cs`, `appsettings.example.json` |
| `tests/GymCore.UnitTests` | `DomainRulesTests.cs`, `MemberPlanValidationTests.cs`, `MembershipRulesTests.cs`, `PaymentRulesTests.cs`, `AttendanceRulesTests.cs`, `DashboardTests.cs`, `GeminiResponseTests.cs` |
| `tests/GymCore.IntegrationTests` | `PostgresFixture.cs`, `SchemaTests.cs`, `ConcurrencyTests.cs`, `MemberPlanCrudTests.cs`, `MembershipFlowTests.cs`, `PaymentFlowTests.cs`, `AttendanceFlowTests.cs`, `DashboardQueryTests.cs` |
| `docs/` | `adr/001-stack.md`, `verification/ENVIRONMENT.md`, `verification/PROGRESS.md`, `verification/TEST-RESULTS.md`, `verification/DEMO.md`, `screenshots/`, `report/REPORT.md`, `report/SUNUM.md`, `superpowers/specs/`, `superpowers/plans/`, `design/` |

Kıvrımlı parantez içindeki adlar ayrı dosyaları ifade eder. Designer `.Designer.cs`/`.resx` are additional same-module files where generated. Don't invent extra layers. Choose explicit `using` and namespace matching paths. Each DTO is an immutable record with only needed fields, records below are canonical; optional fields marked `?`. ID = long, `ct` = CancellationToken; all async calls `Task`/`Task<T>`. Business validation `DomainException` with stable message key, UI translates; technical errors logged without secrets. Every service/query operation opens/disposes a short-lived DI scope in UI; no scope kept for lifetime of MainForm.

### Canonical API and DTO contract (Application)

| DTO | Fields in order |
|---|---|
| `MemberInput` | `string FullName, string? Phone, string? Email` |
| `MemberDto` | `long Id, string FullName, string? Phone, string? Email, bool IsActive` |
| `PlanInput` | `string Name, int DurationDays, decimal Price` |
| `PlanDto` | `long Id, string Name, int DurationDays, decimal Price, bool IsActive` |
| `MembershipInput` | `long MemberId, long PlanId, DateOnly StartDate` |
| `MembershipDto` | `long Id, long MemberId, long PlanId, string MemberName, string PlanName, DateOnly StartDate, DateOnly EndDateExclusive, decimal AgreedPrice, decimal Balance, string Status` |
| `PaymentInput` | `long MembershipId, decimal Amount, PaymentMethod Method` |
| `PaymentDto` | `long Id, long MembershipId, decimal Amount, PaymentMethod Method, DateTimeOffset PaidAt` |
| `VisitDto` | `long Id, long MembershipId, long MemberId, string MemberName, DateTimeOffset CheckInAt, DateTimeOffset? CheckOutAt` |
| `MonthlyCollectionDto` | `DateOnly MonthStart, decimal Amount` |
| `StatusCountDto` | `string Status, int Count` |
| `DashboardDto` | `int ActiveMemberCount, int ExpiringCount, decimal MonthlyCollections, int TodayVisits, IReadOnlyList<MonthlyCollectionDto> MonthlySeries, IReadOnlyList<StatusCountDto> MembershipStatuses, IReadOnlyList<MembershipDto> ExpiringMemberships, IReadOnlyList<MembershipDto> RecentMemberships` |
| `AnalysisMetrics` | `DateOnly From, DateOnly ToInclusive, DateOnly Today, int ActiveMemberCountToday, int ExpiringNext7Days, decimal CollectionsInRangeTry, int VisitsInRange, int NewMembershipsInRange, decimal OutstandingBalanceTodayTry` |
| `AnalysisResult` | `string Summary, IReadOnlyList<string> Findings, IReadOnlyList<string> Recommendations, string Limitations` |

Services: public methods as follows (names and parameter ordering fixed; final `CancellationToken ct` for all). `List` methods take nullable filter where specified, DTO list returns `IReadOnlyList<T>`. Service classes not exposed to Infrastructure; ports below implemented there.

- `MemberService.CreateAsync(MemberInput, ct) → MemberDto`, `UpdateAsync(long, MemberInput, ct) → MemberDto`, `ListAsync(string? search, ct) → IReadOnlyList<MemberDto>`, `DeactivateAsync(long, ct) → Task`, `DeleteAsync(long, ct) → Task`.
- `PlanService.CreateAsync(PlanInput, ct) → PlanDto`, `UpdateAsync(long, PlanInput, ct) → PlanDto`, `ListAsync(ct) → IReadOnlyList<PlanDto>`, `DeactivateAsync(long, ct)`, `DeleteAsync(long, ct)`.
- `MembershipService.SellAsync(MembershipInput, ct) → MembershipDto`, `SuggestRenewalStartAsync(long memberId, ct) → DateOnly`, `ListAsync(long? memberId, ct) → IReadOnlyList<MembershipDto>`, `CancelAsync(long membershipId, ct)`; renewal uses SellAsync with suggested date.
- `PaymentService.RecordPaymentAsync(PaymentInput, ct) → PaymentDto`, `ListAsync(long membershipId, ct) → IReadOnlyList<PaymentDto>`, `GetBalanceAsync(long membershipId, ct) → decimal`.
- `AttendanceService.CheckInAsync(long memberId, ct) → VisitDto`, `CheckOutAsync(long memberId, ct) → VisitDto`, `ListAsync(long? memberId, ct) → IReadOnlyList<VisitDto>`.
- `DashboardService.GetAsync(ct) → DashboardDto`; `BusinessAnalysisService.GetMetricsAsync(DateOnly from, DateOnly toInclusive, ct) → AnalysisMetrics`, `AnalyzeAsync(DateOnly from, DateOnly toInclusive, ct) → AnalysisResult`.

Port contract (`Task<T>` for arrow types; all ct last). Repository returns tracked entity for mutation; `Add/Remove` only stage changes and return `void` (no SaveChanges); UI hiçbir zaman entity kullanmaz. `IClock.UtcNow : DateTimeOffset`, `IClock.Today : DateOnly`; set fake clock in tests. `IUnitOfWork.ExecuteAsync<T>(Func<CancellationToken,Task<T>> operation, CancellationToken ct) → Task<T>` starts transaction, runs operation, commits; rolls back on error. `SaveChangesAsync(ct) → Task<int>` callable inside operation for generated IDs. `LockMemberAsync(long,ct)`, `LockPlanAsync(long,ct)` return Task, throw if missing. Locks before reading mutable tracked entities. Do not run transaction inside another. Use default read committed plus row locking. Existence checks/DTO mapping in same context; no stale cached entity before lock. Void mutations use `ExecuteAsync` returning bool internally.

- `IMemberRepository`: `GetAsync(long,ct) → Member?`, `ListAsync(string?,ct) → IReadOnlyList<Member>`, `HasHistoryAsync(long,ct) → bool`, `Add(Member)`, `Remove(Member)`.
- `IPlanRepository`: `GetAsync(long,ct) → MembershipPlan?`, `ListAsync(ct) → IReadOnlyList<MembershipPlan>`, `NameExistsAsync(string name,long? excludingId,ct) → bool`, `HasHistoryAsync(long,ct) → bool`, `Add(MembershipPlan)`, `Remove(MembershipPlan)`.
- `IMembershipRepository`: `GetAsync(long,ct) → Membership?`, `ListByMemberAsync(long,ct) → IReadOnlyList<Membership>`, `ListDtosAsync(long? memberId,ct) → IReadOnlyList<MembershipDto>` (query computes balances/status using `IClock.Today`), `GetDtoAsync(long,ct) → MembershipDto`, `Add(Membership)`; read memberId from no-tracking projection before locking: `GetMemberIdAsync(long membershipId,ct) → long?`.
- `IPaymentRepository`: `SumAsync(long membershipId,ct) → decimal`, `HasPaymentsAsync(long,ct) → bool`, `ListAsync(long,ct) → IReadOnlyList<Payment>`, `Add(Payment)`.
- `IAttendanceRepository`: `FindOpenByMemberAsync(long,ct) → CheckIn?`, `HasVisitsAsync(long membershipId,ct) → bool`, `ListDtosAsync(long? memberId,ct) → IReadOnlyList<VisitDto>`, `GetDtoAsync(long visitId,ct) → VisitDto`, `Add(CheckIn)`.
- `IStatisticsQuery.GetDashboardAsync(DateOnly today,ct) → DashboardDto`, `GetMetricsAsync(DateOnly today,DateOnly from,DateOnly toInclusive,ct) → AnalysisMetrics`. Convert local date intervals to UTC before filtering timestamps.
- `IBusinessAnalyst.AnalyzeAsync(AnalysisMetrics metrics,ct) → AnalysisResult`.

Domain entity private setters and EF private parameterless ctor. Static factory names: `Member.Create(string fullName,string? phone,string? email,DateTimeOffset now)`, `MembershipPlan.Create(string name,int durationDays,decimal price,DateTimeOffset now)`, `Membership.Create(long memberId,long planId,string planName,int durationDays,decimal agreedPrice,DateOnly start,DateTimeOffset now)`, `Payment.Create(long membershipId,decimal amount,PaymentMethod method,DateTimeOffset now)`, `CheckIn.Create(long membershipId,DateTimeOffset now)`. Each returns its entity. Public getters mirror ER PascalCase fields; `Membership.IsValidOn(DateOnly)`, `Membership.Overlaps(DateOnly start,DateOnly exclusiveEnd)` return bool; `Membership.Cancel(DateTimeOffset)`, `Member.UpdateContact(string,string?,string?)`, `Member.Deactivate()`, `MembershipPlan.Update(string,int,decimal)`, `MembershipPlan.Deactivate()`, `CheckIn.Close(DateTimeOffset)` return void. Cross-entity invariants in service, not constructors. EF mapping `bigint` identities and explicit snake_case names. `PaymentMethod` enum Cash, Card, BankTransfer.

## Commands and progress rules

Run from repo root using PowerShell. Actual restore may require licensed DevExpress feed preconfigured in user-level NuGet config. Do not commit its key. `dotnet --info`, `git --version`, `psql --version`, `dotnet tool restore`, `dotnet restore GymCore.sln`, `dotnet build GymCore.sln -c Debug --no-restore`, `dotnet test tests/GymCore.UnitTests -c Debug`, `dotnet test tests/GymCore.IntegrationTests -c Debug`. Integration DB variable `ConnectionStrings__GymCoreTest`; fixture requires database name `gymcore_test` (parse connection string, reject all other names, check separate DB), creates/reuses isolated test schema or resets tables only there, serializes shared test DB tests. No automatic skip reported as pass. `dotnet run --project src/GymCore.Presentation` after setup. Migration commands in T01.4. Filter example: `dotnet test tests/GymCore.UnitTests --filter FullyQualifiedName~DomainRulesTests`. Tests named below must assert explicit results, not only smoke checks. Write failing tests first when meaningful; for scaffolding manual check is appropriate. Run and record actual expected vs observed, then implement, rerun, review `git diff`, stage only task files, `git commit -m "..."`. Never fabricate a failure or a pass. `docs/verification/PROGRESS.md` records date, task ID, completed paths, commands, actual results, commit hash and blockers (no secrets). If task already completed in repo, inspect actual files/tests and avoid reimplementation.

---

## T01 — Day 1: Foundation (11 Aralık | 1–2 saat odak; eksikler sonraki gün önceliği)

### T01.1 — Environment and risk gate
**Files:** `docs/verification/ENVIRONMENT.md`, `docs/adr/001-stack.md`, `.gitignore`, `README.md`, `AGENTS.md`. **Consumes:** approved design, this plan. **Produces:** exact environment report; repository safe setup.
- [ ] Check Windows SDK, VS .NET Desktop workload, DevExpress license/trial/feed and supported .NET 10, PostgreSQL service + psql, git; check actual repo state. Record versions and availability; no private values.
- [ ] Confirm PostgreSQL local `gymcore` and `gymcore_test`, separate role access (DB owner/migration vs runtime CRUD); run `SELECT current_database(), version();` via each safe local config, expect correct DB names. Never put real passwords in scripts or docs; no external DB exposure. Set environment variables out of git.
- [ ] Verify DevExpress minimal temporary sample outside repo (XtraForm + GridControl), restore/build/open. Discard temporary sample; if failure, stop and diagnose.
- [ ] Create/open repo and GitHub access (public or instructor granted); check git status. Copy handoff docs into correct directories; ignore `bin/obj/.vs`, local config, secrets, logs, dumps, `.env`, local credentials, DevExpress feed config with keys. `git check-ignore` test using dummy file names.
- [ ] Record actual environment and unresolved prerequisites; commit `docs: establish GymCore design and environment requirements`. The authorized public GitHub repository is created by the implementer; remote URL is recorded from GitHub, never invented.

### T01.2 — Gemini connectivity spike (no app code)
**Files:** `docs/verification/ENVIRONMENT.md`. **Consumes:** user's Gemini key env, approved design. **Produces:** working model/API selection or blocker.
- [x] Check `GEMINI_API_KEY` present without printing it. Use official Gemini Developer API docs to test a tiny synthetic prompt using a configured supported model, preferred Interactions API if verified, else documented generateContent. Never copy key to command history or logs; header from env.
- [x] Record actual model ID, endpoint family, response status, and whether structured response is supported. Verify invalid/missing key produces meaningful failure. Do not put test request secrets in repo.
- [x] Confirm API access and apply the fallback rule: Interactions requests timed out, and the documented `generateContent` route succeeded; no fake AI or provider change. If both routes are inaccessible, mark BLOCKED and resolve key/quota/model access; release requires a successful real-AI test. Commit `docs: verify Gemini API prerequisites` when report ready.

### T01.3 — Solution + domain
**Files:** solution, props, test projects, all Domain files and `tests/GymCore.UnitTests/DomainRulesTests.cs`. **Consumes:** T01.1; produces canonical domain API above.
- [ ] Create four projects and two xUnit projects, respecting TFMs. Create DevExpress WinForms project through supported template or standard WinForms with licensed DevExpress references; no standard controls-only final UI. Add references exactly as dependency graph; test references Domain/Application, integration Infrastructure. `dotnet sln GymCore.sln list` expected six projects. Pin compatible packages in Directory.Packages.props. Nullable enabled. Check dependency graph with `dotnet list <project-path> reference` for each of the six projects (replace <project-path> with actual .csproj path).
- [ ] Write tests using canonical factories. `MemberRejectsBlankName`: `Assert.Throws<DomainException>(() => Member.Create("  ", null, null, now));`. `PlanRejectsZeroDays`: `Assert.Throws<DomainException>(() => MembershipPlan.Create("Aylık",0,100m,now));`. `PlanRejectsFractionsBeyondTwo`: price 100.001m throws; `ValidThirtyDayMembership`: start 2026-12-11, duration 30, assert end 2027-01-10 and `IsValidOn(2027-01-09)` true, on 2027-01-10 false; `PaymentRejectsNonpositive`: 0/-1 throws; `VisitRejectsEarlierExit`: close before entry throws. Run domain filter; expect fail due missing definitions, then implement.
- [ ] Implement factories and behavior above; full name 1..120 trimmed, optional phone/email format and lengths, plan name 1..80, duration 1..3650, price 0..9,999,999,999.99 with ≤2 decimals; enum defined, amount >0; end > start; no changing historical price or plan name. Use UTC events; validate dates and overflow gracefully. Normalize optional blank fields to null. Domain is UI/EF-free.
- [ ] Run domain tests + full build; launch minimal DevExpress MainForm placeholder (only first smoke, not final UI). Commit `feat: initialize solution and domain rules`.

### T01.4 — PostgreSQL schema and migration (stretch; otherwise Day 2 first)
**Files:** `GymCoreDbContext.cs`, five config files, `DesignTimeDbContextFactory.cs`, migration files, `.config/dotnet-tools.json`, `PostgresFixture.cs`, `SchemaTests.cs`, `appsettings.example.json` (paths in file map). **Consumes:** T01.3. **Produces:** persistent five-table ER schema.
- [x] Write integration tests `MigrationCreatesFiveTables` (query information_schema, all five names); `ForeignKeyRejectsMissingMember` (insert unknown FK fails); `PlanNameCaseInsensitiveUnique` ("Aylık" and equivalent case duplicate fails, PostgreSQL lower semantics under chosen DB collation verify); `PaymentRejectsZeroAtDb`, `PaymentRejectsUnsupportedMethodAtDatabase` and `VisitRejectsSecondOpenForMembership` (DB constraints). Guard fixture DB name `gymcore_test`. Run expecting fail before migrations.
- [x] Map entity properties and schema exactly to design §6/ER file; use explicit table/column names, max length, identity, `numeric(12,2)`, `date`, `timestamptz`, FK Restrict, indexes and CHECK constraints, allowed payment methods, lower(name) unique via migration SQL, partial unique open visit index. Ensure email/phone/cancelled_at/check_out_at nullable; non-empty text constraint. `DesignTimeDbContextFactory` reads env, error if missing. No `EnsureCreated`.
- [x] Pin `dotnet-ef` 10.x as local tool, add EF Design to startup as required, run `dotnet ef migrations add InitialCreate --project src/GymCore.Infrastructure --startup-project src/GymCore.Presentation --output-dir Persistence/Migrations`; inspect generated SQL (`dotnet ef migrations script --project src/GymCore.Infrastructure --startup-project src/GymCore.Presentation`). Apply `dotnet ef database update --project src/GymCore.Infrastructure --startup-project src/GymCore.Presentation` using migration account for `gymcore`; apply test migrations via fixture to `gymcore_test`, never reset gymcore. Test actual schema and DB permissions.
- [x] Build and run filtered SchemaTests; verify five tables with pgAdmin/psql. Commit `feat: add PostgreSQL schema and initial migration`.

**Day 1 gate:** environment report, approved spec, repository, DevExpress smoke, real DB/API prerequisites recorded, domain build/tests. Stretch: DB migration passes. When a setup dependency is blocked, record it, ask before system changes, and continue independent subtasks in order; pause only dependent subtasks. Do not pretend the gate is complete. Stop at the end of Day 1 and wait for approval before Day 2.

---

## T02 — Day 2: Core Development (12 Aralık | 6–8 saat hedef)

### T02.1 — Ports, persistence, transaction and DI
**Files:** all Abstractions except IStatisticsQuery/IBusinessAnalyst (T03.2/T03.3); repo implementations; `EfUnitOfWork.cs`, `SystemClock.cs`, `DependencyInjection.cs`, `Program.cs`; `ConcurrencyTests.cs`. **Consumes:** T01.3/T01.4. **Produces:** canonical persistence ports, scoped unit of work and clock.
- [x] Test `FailedTransactionRollsBack` (add member, SaveChanges, throw; independent query count unchanged), `MemberLockSerializesWrites` (two connections; second lock waits until first commits, bounded timeout), `TodayUsesIstanbul` (UTC 2026-12-10 21:01 → Dec 11 local). Fail before impl. Use separate scopes/connections, not concurrent operations on same DbContext.
- [x] Implement port contracts and EF repositories; all DTO queries use AsNoTracking for reads and appropriate joins/projections. Implement `ExecuteAsync<T>` transaction; `LockMemberAsync`/`LockPlanAsync` issue parameterized `SELECT ... FOR UPDATE`, materialize inside transaction, not outside. `SaveChangesAsync` never automatically commits. Preserve required lock order. Member/plan deletion locks rows and checks history; payments and check-ins lock member. No direct UI SQL. Clock TimeZoneInfo `Europe/Istanbul` or Windows `Turkey Standard Time`.
- [x] Register scoped DbContext, unit of work, repos, application services as added later; DI root configuration uses `ConnectionStrings__GymCore`; resolve UI scope on operation, dispose after await. Config errors safe. Run ConcurrencyTests (including later additions when present), build, commit `feat: implement transactional persistence and DI`.

### T02.2 — Members and membership plans CRUD (vertical slice)
**Files:** Member/Plan DTO+service, MemberView/PlanView, MemberPlanValidationTests, MemberPlanCrudTests, resources strings; DI register services. **Consumes:** T02.1. **Produces:** FR-01/02.
- [x] Tests `CreateUpdateReadDeleteUnusedMember`: save "Örnek Üye", update contact, retrieve by search, delete, assert no record; `CannotDeleteMemberWithHistory`: create historical membership via fixture, delete throws, row stays; `InactiveMemberWithOpenVisitRejected`; `DuplicatePlanNameRejected` (same case-insensitive name); `RejectsInvalidEmailAndPrice` (e.g. `bad-email`, -1); `PlanWithHistoryCannotDelete`; `DeactivateKeepsHistory`. Tests use service inputs and fixed UTC clock; fixtures create required data through Domain + DB until T02.3. Run fail.
- [x] Implement canonical CRUD services, trim/validation, case insensitive plan uniqueness at DB and service with safe exception mapping, transaction locks and deletion policy; member search case-insensitive, SQL parameterized. Error keys map Türkçe. Implement member and plan DevExpress GridControl/GridView, edit dialog TextEdit/SpinEdit, search, deactivate and delete confirmation. Show all with status filters, reload only after successful commit. Buttons disabled while operation running.
- [x] Run both filtered tests and manual create/edit/delete/deactivate flow; reopen app, verify persisted data. Commit `feat: implement member and plan management`.

### T02.3 — Membership sale and renewal
**Files:** MembershipDto/Service, MembershipView, MembershipRulesTests, MembershipFlowTests, ConcurrencyTests. **Consumes:** T02.2; uses plan/member locks. **Produces:** FR-03.
- [x] Tests `AdjacentRenewalAllowed`: initial 11 Dec, 30 days, renewal Jan 10 allowed; `OverlappingSaleRejected`: Jan 9 rejected; `InactivePlanOrMemberRejected`; `PlanEditPreservesSnapshot`: initial Aylık 1000m/30 days, plan update 1500m/60 days, old membership unchanged; `FutureUnusedCanCancel`, `StartedOrUsedCannotCancel`, `RenewalSuggestionUsesMaxTodayAndEnd`; `ConcurrentOverlappingSalesOnlyOneSucceeds` two scoped connections. For tests set salon Today 2026-12-11. Assert exactly one record on concurrent attempt and no overlap. Run fail.
- [x] Implement SellAsync in transaction: lock member, validate active, lock plan, validate active, verify start >= Today and date range, check noncancelled overlaps using half-open interval, snapshot name/price, add/save, fetch DTO and commit. Cancellation lock + recheck no payments/visits and future start. No physical delete. Use exclusive date internally and display last valid day (`EndDateExclusive.AddDays(-1)`). Renewal suggestion from noncancelled memberships.
- [x] Implement MembershipView with LookUpEdit member/plan, DateEdit, calculated last day/price, list/filter/status, renew and cancel actions. Tests + manual sale/renew/cancel, build. Commit `feat: implement membership sales and renewals`.

### T02.4 — Payments and balances
**Files:** PaymentDto/Service, PaymentView, PaymentRulesTests, PaymentFlowTests, ConcurrencyTests. **Consumes:** T02.3. **Produces:** FR-04.
- [x] Tests `PartialThenFullPayment`: price 1000m, pay 400m → 600m balance, pay 600m → zero; `InvalidPaymentRejected`: 0,-1,600.01m when 600m due, unsupported enum, 1.001m; `ExpiredMembershipDebtCanBePaid`; `CancelledMembershipRejectsPayment`; `ConcurrentPaymentsCannotOverpay`: due 600, two 400 requests, exactly one succeeds and balance 200. Assert history immutable and no excess. Run fail.
- [x] Implement RecordPaymentAsync: get memberId no tracking, lock member, reread membership + sum, reject cancelled/invalid or above remaining, Add/SaveChanges, return PaymentDto. PaymentMethod display localized; no card data. GetBalanceAsync calculates from DB, no separate balance column. No delete/edit refund in v1.
- [x] PaymentView: choose membership, show agreed price/paid/balance, amount SpinEdit with two decimals, method selector, history grid, confirmation, refresh affected view. Test all methods + manual partial/full/debt. Commit `feat: add payment recording and debt tracking`.

### T02.5 — Attendance
**Files:** AttendanceDto/Service, AttendanceView, AttendanceRulesTests, AttendanceFlowTests, ConcurrencyTests. **Consumes:** T02.3/T02.4. **Produces:** FR-05.
- [x] Tests `ValidMembershipAllowsCheckInEvenWithDebt`; `ExpiredOrInactiveDenied`; `DuplicateOpenVisitDenied`; `ConcurrentCheckInOnlyOneOpen` across two contexts; `CheckOutAfterMembershipExpiryAllowed`; `CheckOutWithoutOpenVisitRejected`; `MemberDeactivateRequiresCheckout` (also T02.2). Assert one open visit after race and exit timestamp >= entry; test clock Dec 11 and advanced to Jan 10. Run fail.
- [x] Implement CheckInAsync: lock member, check active, find exactly one valid membership, reject if open visit across any membership, add/save; DB unique partial index secondary defense. Checkout lock member, find open visit independent of now validity, close/save. No physical device or retrospective timestamp. Return DTO after saving.
- [x] AttendanceView: member search, status and current visit, entry/exit controls, visit history; duplicate action disabled; clear message on denied. Run tests, manual end-to-end `member → plan → membership → payment → entry → exit`. Commit `feat: implement gym attendance workflows`.

**Day 2 gate — PASS (13.12.2026):** FR-01–05 use real PostgreSQL; build and all 9 unit/41 integration tests pass, including transaction/concurrency cases; CRUD and the attendance flow are operable in DevExpress. Manual end-to-end flow used only the synthetic T02 demo member, plan, membership and payment. Visual polish remains in T03. No Day 3 task was started.

---

## T03 — Day 3: UI & AI Integration (13 Aralık | 6–8 saat hedef)

### T03.1 — Shell, localization, design consistency
**Files:** MainForm, ThemeManager, Resources/Strings.resx, UiErrorPresenter, UiOperation, all five existing views. **Consumes:** T02.2–09. **Produces:** FR-08, visual system.
- **Execution status (13.12.2026)** — PASS. Verified seven real DevExpress views at 1280×720 and 1440×900 with DeviceDpi 120. [Manual checks and screenshots](../../verification/DEMO.md) record physical dimensions, logical image sizes and focus order.
- [x] Manual checks before changes and verification after fixes — 1280×720 and 125% DPI, keyboard tab order, resizable form, Turkish chars, `1.234,56 ₺` interpretation. Identify issues. Add test for culture parsing if custom parsing used; prefer DevExpress numeric controls bound to decimal, no manual parse.
- [x] Implement XtraForm/AccordionControl sidebar with seven routes, shared header/body, orange active selection, dark skin/palette, consistent fonts spacing (8/16/24 px), grids readable, clear row actions. Central `.resx` resource retrieval (all UI text including errors, DevExpress localization when installed); no hardcoded visible English labels except brand. Maintain focus, contrast, empty/loading/error/success states; async operations through per-use-case scope, try/catch, cancellation, finally re-enable buttons. Avoid cross-thread UI errors. Navigation refresh after mutations; dispose views safely.
- [x] T03 kapsamındaki manuel kontrol, 14.12.2026 tarihli görsel güncellemeden öncedir. Güncel beyaz-mavi palet ve canlı ekran doğrulaması `docs/verification/UI-REFRESH.md` içinde ayrı izlenir. Commit `style: unify Sport Black and Orange DevExpress UI`.

### T03.2 — Dashboard and statistics
**Files:** IStatisticsQuery, DashboardDto/Service, EfStatisticsQuery, DashboardView, DashboardTests, DashboardQueryTests, AnalysisMetrics DTO (shared with T03.3). **Consumes:** T02.3–10. **Produces:** FR-06, metric query for AI.
- [x] Tests `EmptyDatabaseReturnsZeros` and six month points all zero; `ActiveCountDistinctAndExcludesInactive` (future/expired/inactive omitted); `ExpiringWindowSevenDays` (last valid day Today+6 included, +7 excluded); `CollectionsUsePaymentDateNotSaleDate` (100m previous month, 400m today -> current 400m); `VisitsCountSeparateVisits`; `UtcMidnightUsesIstanbul` (Dec 10 21:01 UTC belongs Dec 11); `AnalysisUsesSelectedRangeAndNoNames`. Seed fixed example data in isolated test DB; assert exact numbers. Run fail.
- [x] Implement DashboardService via query port, EF projected aggregate queries; status as per spec §10.1; current month and previous 5 months with zero filling, expiry list and recent memberships (latest 10 by CreatedAt/id), counts/balances in DB or correct projected calculations; convert local half-open days/months to UTC bounds. AnalysisMetrics time windows explicit, sum all uncancelled outstanding balances today, no PII. No model needed for KPI.
- [x] DashboardView: 4 KPI cards, 6 month ChartControl, status donut or bar chart, approaching expiry and recent membership GridControl; realistic empty state; refresh on opening and after save. Test DB outputs and screenshots; commit `feat: add live dashboard and analytics metrics`.

**T03.2 gate — PASS (13.12.2026)** — After a partial payment and a closed visit the refreshed dashboard showed two active members, one approaching expiry, 969.12 TRY collected and one visit. Independent PostgreSQL totals agreed. See [dashboard](../../screenshots/archive/2026-12-13-black-orange/t03-dashboard.jpg) and [progress](../../verification/PROGRESS.md).

### T03.3 — Gemini AI Business Analyst
**Files:** IBusinessAnalyst, BusinessAnalysisDtos/Service, `GeminiBusinessAnalyst`, DI, AnalyticsView, GeminiResponseTests. **Consumes:** T01.2/T03.2. **Produces:** FR-07, genuine analysis.
- [x] Fake HttpMessageHandler tests: `PayloadOnlyContainsApprovedMetrics` (exact metric allowlist; no names, ids, phone, email, DB connection/key in body); `ValidResponseParsed` with findings/recommendations/limitations; `InvalidEmptyOversizedResponseRejected`; 400/401/403 are not retried; 429 and 503 retry exactly once with bounded delay; cancellation and timeout; `EmptyMetricsDoNotCallAnalyst`; reverse and >365-day range. No real network in unit tests.
- [x] Implement inclusive 1–365-day metrics query and 30-day UI default. AnalyzeAsync uses only computed metrics, refuses empty data and invokes IBusinessAnalyst with cancellation. Adapter uses verified T01.2 `generateContent`, `HttpClient` TLS, environment key in `x-goog-api-key` header, verified model fallback, 30-second operation budget and at most one bounded transient retry. Response limited to 12,000 bytes and validates summary/findings/recommendations/limitations, max three findings/recommendations, plain-text output. Turkish prompt uses supplied figures only and labels recommendations. Safe errors; no payload/key logs, DB writes, SQL or tools.
- [x] AnalyticsView includes date range, DB metric preview, Analyze/Cancel and loading, result and safe error states. Run the live UI with synthetic aggregates, record the verified model, HTTP status and actual result screenshot. Check that errors leave the result empty and that other screens work without a network call. Original commit `feat: integrate Gemini business analyst`, follow-up `60b4a8c`.

**T03.3 gate — PASS (13.12.2026)** — The original adapter-only check was insufficient. A measured HTTP 503 followed by a stalled retry reproduced the 30-second limit with Gemini 3.8 Flash. The live models list confirmed `gemini-3.5-flash-lite`. The same Gemini API returned HTTP 200 and a validated analysis twice after applying the response schema, once via the model setting and once as the verified default. [Successful UI analysis](../../screenshots/archive/2026-12-13-black-orange/t03-default-gemini.jpg) · [Timeout state](../../screenshots/archive/2026-12-13-black-orange/t03-timeout.jpg).

### T03.4 — Demo seed, integration gate and optional export
**Files:** DemoSeeder, optional `Modules/Members/MemberExport.cs`, `docs/verification/DEMO.md`, screenshots. **Consumes:** T03.3. **Produces:** deterministic demo scenario; optional Excel only after gate.
- [x] Implement explicit `--seed-demo --confirm-demo-only-data` action. It checks the requested and actual DB name are exactly `gymcore`, counts all five business tables and refuses any nonempty database before writes. The synthetic no-contact scenario contains members, plans, an in-date partial payment, expiring and upcoming memberships, and a closed visit; dates come from the salon clock. All inserts are in one unit-of-work transaction using domain factories and respecting application rules for sale dates. Emptiness is checked under the same transaction's table locks. Unit tests cover every guard and generated scenario. A live invocation against the existing non-empty `gymcore` database was refused with “no records changed”; no existing data was touched.
- [x] Execute all tests and a full synthetic walkthrough with member and plan creation, sale, partial payment, admission with debt, check-out, refreshed dashboard and genuine in-app Gemini analysis. Verify that a second seed cannot duplicate or alter rows. [Manual evidence, screenshots and fixes](../../verification/DEMO.md) and [test results](../../verification/PROGRESS.md) recorded. Excel is optional and was excluded by the user's instruction to add no features.
- [x] Commit `chore: prepare synthetic demo scenario` after tests and security review; stop feature development at Day 3 close. Do not start T04 until user approval.

**Day 3 gate — PASS (13.12.2026)** — FR-01–08 verified. All 12 T03 checklist items are complete. Build passed with the DevExpress trial warning DX1000. All 54 unit and 48 PostgreSQL integration tests passed with no skips. The existing application database was left untouched in this verification. Work stops here pending explicit approval for T04.

---

## T04 — Day 4: Quality & Release (14 Aralık | 4–6 saat hedef)

**Uygulama kaydı (13.12.2026):** Kullanıcı onayıyla Gün 4 bu tarihte başlatıldı. Bağımsız testler, güvenlik/kod incelemesi ve teslim dokümanları doğrulandı. DevExpress trial/EULA koşulu nedeniyle temiz UI kurulum testi ve v1.0.0 yayımlama kapısı **BLOCKED**; bkz. `docs/verification/TEST-RESULTS.md` ve `docs/verification/ENVIRONMENT.md`.

### T04.1 — Clean install, regression and security
**Files:** `docs/verification/TEST-RESULTS.md`, actual bugfix files, screenshots. **Consumes:** T03.4. **Produces:** reproducible release evidence.
- [x] Gereksinim izlenebilirliği gözden geçirildi. `dotnet restore GymCore.sln`, Release derlemesi, 54 birim testi ve 48 PostgreSQL entegrasyon testi çalıştırıldı; gerçek sonuçlar `docs/verification/TEST-RESULTS.md` içinde.
- [x] Public repo ayrı bir temiz klona alındı; temiz klonda 54 birim + 48 entegrasyon testi geçti. Bu doğrulama var olan, korumalı `gymcore_test` veritabanını kullandı; üretim `gymcore` veritabanına dokunulmadı.
- [ ] Yeni boş demo veritabanına migration/runtime rolüyle uygulama kurulumu, GUI açılışı ve T04 uçtan uca akışı **BLOCKED**: DX1000/trial koşulu. T03'teki 1280×720, %125 DPI, klavye sırası ve gerçek demo kanıtı ayrı kayıtta korunuyor; T04 clean-install testi olarak sayılmıyor.
- [x] Tracked dosyalar ve Git geçmişi sır eşleşmeleri, API anahtarı örüntüsü ve gerçek kişisel veri açısından tarandı; eşleşme yok. Katman ve doğrudan veritabanı erişim sınırları, sorgu parametreleme, demo seed koruması incelendi. Bilinen açık içeren NuGet paketi bulunmadı. Yük testi yapılmadı.
- [x] `dotnet format GymCore.sln --verify-no-changes --no-restore` sonucu başarısız olarak kaydedildi; `.editorconfig` CRLF kuralı ile mevcut satır sonları arasındaki geniş farktan dolayı toplu biçimlendirme uygulanmadı. Kaynak düzeltmesi gerektirmeyen biçim bulgusu release engeli olarak raporlandı.
- [ ] DevExpress lisans hakkı ve temiz kurulum UI doğrulaması sonuçlanana kadar T04.1 release kanıtı tamamlanmış sayılmaz. Derleme/test ve inceleme kayıtları `TEST-RESULTS.md` içinde.

### T04.2 — README, academic report and demo
**Files:** README.md, `docs/report/REPORT.md`, `docs/report/SUNUM.md`, `docs/verification/DEMO.md`, `docs/screenshots/`, architecture + ER + UML (spec). **Consumes:** verified results. **Produces:** required deliverables.
- [x] README proje amacı, özellikler, doğrulanmış sürümler, güvenli yerel kurulum/değişken örnekleri, migration/test/demo adımları, gerçek bağlantılar ve kısıtlarıyla güncellendi; doğrulanmamış clean-install çalışıyor iddiası yok.
- [x] Türkçe proje raporu, doğrulanmış test sonuçları ve gerçek sentetik demo ekranlarıyla hazırlandı. Öğrenci adı/numarası yalnızca yerel DOCX/PDF kapağına eklendi; PDF 7 sayfa olarak dışa aktarıldı ve her sayfası görsel olarak incelendi. Kimlik bilgileri public GitHub içeriğine eklenmedi. `REPORT.md` kamuya açık, kimliksiz çalışma içeriğidir.
- [x] Sunum özeti ve 7 slaytlık düzenlenebilir PPTX üretildi; Artifact Tool paket doğrulaması ve tüm slayt render'ları incelendi. Gerçek arayüz ve Gemini görselleri T03 sentetik demosundan kullanıldı.
- [ ] Canlı uçtan uca prova ve bu provanın süresi T04'te alınmadı; DevExpress trial lisans kapısı nedeniyle bu sunum kabul adımı **BLOCKED**. T03 DEMO.md ve gerçek ekran görüntüleri önceki doğrulamaları gösterir.
- [x] ER dokümanındaki doğrulanmış PostgreSQL/EF Core sürüm ve şema notları güncellendi. Şema değişmediği için ER PNG yeniden üretilmedi.

### T04.3 — Release / final handoff
**Files:** `docs/verification/PROGRESS.md`, `docs/verification/TEST-RESULTS.md`, final deliverables. **Consumes:** T04.1/T04.2. **Produces:** v1.0.0 only if evidence supports it.
- [x] Public GitHub erişimi, temiz klon testleri ve gerçek remote doğrulandı. README, Markdown rapor, DOCX/PDF çıktısı ve 7 slaytlık PPTX dosya/paket/render kontrollerinden geçti. PowerPoint uygulamasında açma veya canlı sunum provası yapılmadı.
- [ ] v1.0.0 tag'i/Release **oluşturulmadı**: trial/EULA koşulu altında DevExpress'le uygulama oluşturma/dağıtma hakkı doğrulanmadı; temiz GUI kurulum ve demo da tamamlanmadı. Force push veya mevcut DB üzerinde yıkıcı işlem yapılmadı.
- [x] Açık kalan kriterler, gerçek sonuçlar, kurulum bağımlılıkları ve GitHub adresi `TEST-RESULTS.md`, `PROGRESS.md` ve README'de kaydedildi. Final durum release candidate; v1.0.0 tamamlandı olarak sunulmuyor.

**Gün 4 kabul kapısı (13.12.2026): BLOCKED.** Bağımsız build/test, güvenlik/kod incelemesi, README, ER dokümantasyonu, yerel rapor çıktıları ve sunum artefaktı doğrulandı. DevExpress lisans koşulu ile engellenen GUI clean install, T04 canlı prova ve v1.0.0 release tamamlanmadı. Kullanıcıya durum raporu verildikten sonra burada durulacak.

## Traceability / final checklist

| PDF criterion | Task and evidence |
|---|---|
| 25 İşlevsellik | T02.2–09, T03.2/T03.3, T03.4; live end-to-end and CRUD |
| 20 OOP ve kod | T01.3/T02.1–09/T04.1; entities, encapsulation, interfaces/polymorphism, collections, exception handling; clear layer refs |
| 15 Veritabanı | T01.4/T02.1/T02.3–09; PostgreSQL real integration and transactions, ER/migration |
| 10 DevExpress | T01.3/T02.2–10/T03.2/T03.3; screenshots and demo |
| 10 GitHub | T01.1 and each actual task commit, T04.2 README/T04.3 access |
| 10 Yazılı rapor | T04.2 actual report and verified source references |
| 10 Demo | T03.4/T04.2/T04.3 live walkthrough, presentation |
| +10 AI (zorunlu kabul) | T01.2/T03.3/T03.4, genuine Gemini result + errors and privacy |

## Self-review and transfer

- Source spec and separate ER included; core FR-01–08 map T02.2–12; Specification test IDs remain T01–T13 and are distinct from implementation subtask IDs in this plan. Check dates, fields, FK and API contract before first implementation. SQL scripts, exact package patches and API model are verified locally, not fabricated. `UK lower(name)` denotes functional unique index, not a column. Plan names and method contracts deliberately fixed; add non-breaking local helpers if needed. Report/sunum content and GitHub access are user environment deliverables, not generated software yet.
- The user approved the v0.9 business assumptions and this plan on 2026-12-11. The task hierarchy was reorganized into four day-level tasks without changing architecture, technologies, features, or acceptance scope. Development is authorized for Day 1 only until its gate passes; later days require fresh user approval. If a conflict is found, explain and amend design first. No independent runtime review or tests performed by planning assistant.
- References: uploaded dönem proje föyü (s.1–4), brainstorming PDFs, `https://github.com/obra/superpowers/blob/main/skills/writing-plans/SKILL.md`, `https://sporsis.com/` (feature inspiration only), technical sources in spec.

## Final teslim yeniden kontrolü — 21.12.2026

Kullanıcı NTP örnek raporu ve final teslim maddelerini gözden geçirme yetkisi verdi. Ek NTP gereksinimleri arasında uygulama PDF çıktısı ve Setup.exe bulunur.

| NTP final kriteri | Durum | Kanıt / engel |
|---|---|---|
| Release birim testleri | PASS | 61/61 geçti |
| PostgreSQL entegrasyon testleri | PASS | 49/49 geçti, yalnız `gymcore_test` |
| Gemini API | PASS sınırlı | Adapter gerçek API’de sentetik metrikle yanıt verdi; UI akışı değil |
| Güvenlik paketi taraması | PASS | Bilinen zafiyet yok |
| Son DevExpress Release derlemesi | BLOCKED | Kurulu DX1000 evaluation/trial; güncel UI kaynakları için derleme yapılmadı |
| Her modülün güncel UI testi | BLOCKED | Güncel pencere ve son arayüz kontrol edilmedi |
| 1280×720 ve %125 DPI | NOT VERIFIED | Gerçek uygulama penceresinde ölçülmedi |
| Uygulama PDF raporu | PARTIAL | Application/Infrastructure QuestPDF service, 61/49 test içinde doğrulandı ve gerçek `gymcore` salt-okunur metrikleriyle örnek PDF üretildi; `docs/report/examples/` altında teslim edildi; UI düğmesi/SaveFileDialog bağlanmadı |
| Öğrenci bilgili final rapor | PUBLISHED | 22 sayfalı PDF, kullanıcının açık yayımlama talimatıyla `docs/report/GymCore_AI_Final_Raporu_2026-12-21.pdf` yoluna yüklendi |
| Setup.exe ve kurulum testi | BLOCKED | Trial altında DevExpress dağıtım hakkı yok; setup dosyası oluşmadı |
| v1.0.0 GitHub Release | BLOCKED | Lisans, kurulum ve diğer kabul kriterleri açık |

Birim ve entegrasyon testleri Release test projelerinde geçti. `dotnet list GymCore.sln package --vulnerable --include-transitive` bilinen zafiyet bulmadı. Gemini adapter sentetik ölçülerle 10.655 ms’de yanıt döndürdü. `git diff --check` whitespace hatası bulmadı.

DevExpress trial/redistribution kısıtı için resmî [WinForms Controls EULA](https://www.devexpress.com/support/eulas/winforms-controls.xml) dikkate alındı. PDF için ücretsiz [QuestPDF Community](https://www.questpdf.com/license/configuration.html) seçeneği kullanıldı; bu DevExpress lisansı sağlamaz. NTP UI/kurulum kriterleri tamamlandı olarak gösterilmedi. Master Plan final release kapısı BLOCKED kalır.

### Final raporun GitHub'a yayımlanması — 21.12.2026

Kullanıcı, revize edilmiş 22 sayfalı final PDF'yi `docs/report/` altına yayımlamayı ve README'den bağlamayı açıkça istedi. PDF kapağındaki öğrenci adı ve numara bu yayımlama talimatı kapsamındadır. Bu belge yayını rapor teslim dosyasını sağlar; uygulamanın PDF export özelliğini, Setup.exe'yi, DevExpress dağıtım lisansını veya v1.0.0 release kabulünü tamamlamaz. Lisans konusu beklemede; uygulama release kapısı **BLOCKED** kalır.

### Güncel takip — 21.12.2026

QuestPDF rapor hizmeti ve iki katmanlı testleri tamamlandı. `gymcore` DB'den toplu veri PDF çıktısı doğrulandı. Ürün UI'sinde çağrı noktası yok. Ücretsiz DevExpress WinForms hakkı bulunmadığından tam solution Release build, güncel form/DPI/klavye ekran kontrolleri, gerçek kurulum görüntüleri, Setup.exe ve final release açık kalır. Ücretli lisans alınmayacak; final gate **BLOCKED**.

### Güncel takip — 22.12.2026

İlk dönem proje föyü ve NTP-Rapor şablonu tekrar madde madde incelendi. Föy ve rapor şablonu için uygunluk matrisi, kaynak koda dayalı OOP örnekleri, karşılaşılan zorluk/çözüm tablosu ve demo senaryosu rapora eklendi. Application/Infrastructure PDF servisi `gymcore` üzerinde salt-okunur transaction ile gerçek toplu metriklerden örnek dosya üretti; `docs/report/examples/GymCore_Toplu_Isletme_Raporu_2026-12-22.pdf`. Bu, uygulama UI akışının tamamlandığı anlamına gelmez.

Kullanıcı üniversite/DevExpress’ten ücretsiz yazılı izin alacağını bildirdi. Yazı henüz teslim edilmedi; UI değişikliği, güncel form ekran görüntüleri, tam WinForms Release build, DPI kontrolü, Setup.exe ve temiz kurulum beklemede. Eski deck’in test sayıları güncellendi ve eski UI slaytı arşiv diye etiketlendi. Final release gate **BLOCKED**.

### Final rapor kanıtı ve test tekrarları — 22.12.2026

İlk dönem föyü ve NTP rapor şablonu için madde bazlı uygunluk matrisi final rapora işlendi. Final akademik PDF 29 sayfa olarak üretildi, strict parser ile kontrol edildi ve 29 sayfanın tamamı render edilip yerleşim açısından incelendi. Ek C’de gerçek `Member`, `IBusinessAnalyst` ve Gemini adaptörü kod bildirimleri ile interface portunun tüketimi açıklandı; bölüm 6’ya proje konu seçimi gerekçesi eklendi. Gerçek PostgreSQL aggregate PDF örneği rapora yerleştirildi.

Release test projeleri yeniden sırayla çalıştırıldı: unit 61/61, `gymcore_test` integration 49/49. Çözümün tümü için WinForms Release derlemesi, PDF UI düğmesi, güncel form/DPI testi ve Setup.exe hâlâ çalıştırılmadı; bunlar için kullanıcı DevExpress’ten/üniversiteden yazılı ücretsiz izin bekliyor. Bu takip kaynak mimarisini veya proje kapsamını değiştirmez.

### Bekleyen kaynakların eşitlenmesi — 22.12.2026

Bu bakım yayını günlük görevleri yeniden açmaz. Güncel DashboardDto, önceki alanlarına ek olarak `IReadOnlyList<DailyVisitCountDto> WeeklyVisits`, `IReadOnlyList<VisitDto> RecentVisits` ve `PeakVisitWindowDto PeakVisitWindow` içerir. Bunlar onaylı görsel yenilemedeki gerçek istatistikleri taşır; DB şeması, iş kuralları, AI allowlist ve Clean Architecture değişmez.

Kaynak incelemesi ve Release test projelerinde 61 birim/49 PostgreSQL entegrasyon testi geçti. Arayüz kaynağı statik olarak incelendi; tam WinForms derlemesi, güncel canlı UI/klavye/DPI kontrolleri doğrulanmadı. Sol menü açma/kapama bulgusu açık. 19 eski T03 görüntüsü `docs/screenshots/archive/2026-12-13-black-orange/` altına taşındı ve eski kanıt bağlantıları korundu. Güncel final PDF 30 sayfadır; 30. sayfa kaynak eşitleme ekidir. Önceki 22/29 sayfa kayıtları tarihsel nüshalara aittir. Ayrıntı: [kaynak incelemesi](../../verification/SOURCE-SYNC.md). T04 final kabul kapısı **BLOCKED** kalır.

### Resmî ikon bağlantısı — 22.12.2026

Kullanıcının verdiği `GymCore-AI.ico`, EXE/MSBuild, ortak form başlık/görev çubuğu ve gelecek Setup/MSI bağlantılarının tek kaynağıdır. Yerel masaüstü kısayolu bu dosyaya bağlandı. ICO, property/resource bağlantıları ve DevExpress kullanmayan .NET probe'u doğrulandı. Güncel GymCore EXE'si yeniden derlenmedi; gerçek uygulama/Setup ikonunun canlı doğrulaması açık kalır. Bu kaynak/config görevi T04 derleme, lisans, Setup veya release kapılarını PASS yapmaz. [Doğrulama kaydı](../../verification/APP-ICON.md).

### Yalıtılmış demo ve UX hazırlığı — 27.12.2026

Kullanıcı yeni demo gereksinimlerini verdi ve geçerli DevExpress yetkisi henüz bulunmadığı için yalnız bağımsız hazırlıklara devamı seçti. Ayrı `gymcore_demo` girişi, 15 kişi/3 paket ve ilişkili tarih/ödeme/ziyaret senaryosu, tekrar/eşzamanlı seed koruması, CLI ve yeni demo-only test şemaları eklendi. Üretim/test validatörleri veya şema değiştirilmedi. 74 birim ve yeni demo grubunda 5 entegrasyon testi PASS; korunan iki DB'nin iş tablosu hash'leri aynı. Gerçek demo metrik PDF'si ve gerçek Gemini adaptör yanıtı doğrulandı. Bu iki çıktı UI testi değildir.

Final PDF 32 sayfaya güncellendi; son iki sayfa demo kanıtı ve gerçek PDF örneğidir. Yeni plan [demo hazırlığı](2026-12-27-demo-preparation-plan.md) ve kanıt [DEMO-PREPARATION.md](../../verification/DEMO-PREPARATION.md) içinde. Menü/düğme düzeltmeleri, seçili üye UI satışı, global UI yenileme, hazır GUI demo kısayolu/banner, ekran görüntüleri ve canlı/DPI kabulü henüz yapılmadı. T04 final kabulü **BLOCKED** kalır.

## 29 Aralık · Kullanıcının onayladığı son ek kapsam

WinForms alternatifinde üyelik dondurma ve erken kaldırma eklendi. Bu kullanıcı isteği önceki kapsamı genişletir. Geçen takvim günleri kadar uzatma, giriş engeli, dondurma geçmişi ve üye kilidi altında çakışma denetimi uygulanır. Ödeme uyarıları ve menü hizalaması düzeltildi. İki mod ortak kaynaktır. Ana dal ve DevExpress kolu korunur. Akademik DevExpress istisnası açık kalır.

Kanıtlar PROGRESS.md, MembershipFreezeTests, PresentationDemoIntegrationTests ve button-checks kayıtlarındadır.

## 29 Aralık · Günlük kullanım arayüz düzenlemesi

Kullanıcı onayıyla ana düğmeler sadeleştirildi, ikincil işlemler menülere ve geçmiş detay sekmelerine taşındı. İş kuralları ve veri modeli korunur. Bağımsız Yenile düğmesi yerine işlem, arama/filtre ve ekran seçimi yeniler. Standart WinForms için akademik DevExpress istisnası açık kalır. Güncel kanıt BUTTON-CHECKS.md içindedir.

## 29 Aralık · Güncel teslim belgelerinin son düzenlemesi

Kullanıcı yalnız son belgelerin yeniden hazırlanmasını istedi. Uygulama kaynağı 7e19f13 olarak korundu. Özgün Donem_Projesi_Foyu.pdf ve NTP-Rapor Dosyası.pdf tüm sayfalarıyla karşılaştırıldı. Kamu raporu 34 sayfa ve sunum 13 slayt olarak yenilendi. Güncel gündüz/gece, AI bekleme ve detay ekranları kullanıldı. Kişisel katkı bölümü doğrulanmış beyana göre birinci tekil şahısla yazıldı; AI desteği açıklandı. Kişisel öğrenci bilgili nüsha masaüstünde, kamu nüshası ayrı tutuldu.

Güncel gereksinim matrisi docs/report/REPORT.md içindedir. DevExpress istisnası, konu kotası/sınıf sunumu, bağımsız 1280×720/%125 DPI ve yeni Windows temiz kurulum koşulları açık kalır. Bu belge teslimi T04 akademik kabulünü veya v1.0.0 kapısını kapatmaz. Uygulama testleri bu belgeler için yeniden çalıştırılmış sayılmaz; son doğrulanmış 95/61 ve iki mod UI/AI kanıtları kaynak gösterilir.
