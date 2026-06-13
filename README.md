# MyClinic — reference implementation for *Software That Lasts*

> This is the English-identifier mirror of the Danish reference repository (github.com/bromose/MinKlinik) for the book *Software That Lasts*. The two repositories are functionally equivalent and follow the same chapter-branch convention.

A clinic booking system built with Clean Architecture, DDD, CQS and the Composition Root pattern (`internal sealed` use case implementation + public contract + DI extension) in C# 13 / .NET 10. **MyClinic is the running example in the textbook *Software That Lasts — Professional C# Development with Clean Architecture, DDD and Parallelism*** (Bromose Publishing, 2026, ISBN 978-87-976951-1-1).

The book explains *why* — this code shows *how*. The repo has selected **branches** that mark the *starting state* of a chapter, plus `main` with the complete solution.

## How do you use the repo?

```bash
git clone https://github.com/bromose/myclinic.git
cd myclinic

# See the finished codebase (all 25 chapters implemented)
git checkout main

# Or jump to the starting state of a specific chapter
git checkout ch-03    # state at the start of ch. 3 = after ch. 2
git checkout ch-13    # state at the start of ch. 13 = after ch. 12
git checkout ch-22    # state at the start of ch. 22 = after ch. 21

# Build and run the tests
dotnet build
dotnet test

# Run one of the host applications
dotnet run --project src/MyClinic.Console
dotnet run --project src/MyClinic.Api
dotnet run --project src/MyClinic.Blazor
```

> **Read the book first.** The repo is a *reference implementation*, not a tutorial. The book's chapters introduce the concepts step by step; here you see the end result assembled. If you don't have the book, start at `leanpub.com/software-der-holder`.

## Branch convention

The repo has 9 branches. Each ch-branch marks **the state at the start of that chapter** = the finished state after the preceding chapter.

| Branch  | State | Corresponds to "after chapter" |
|---------|-------|--------------------------------|
| `ch-01` | Empty baseline before ch. 1 | — (start) |
| `ch-02` | After ch. 1 | 1 |
| `ch-03` | After ch. 2 (SRP/OCP/LSP/ISP) | 2 |
| `ch-13` | After ch. 12 (Domain + UseCases + EF Core 10) | 3-12 |
| `ch-17` | After ch. 16 (LINQ + Web + Forms) | 13-16 |
| `ch-22` | After ch. 21 (Strategy + parallelism + async) | 17-21 |
| `ch-23` | After ch. 22 (Tasks and Parallel CPU-bound) | 22 |
| `ch-24` | After ch. 23 (Parallel Strategy integration) | 23 |
| `main`  | The complete solution (after ch. 25) | 24-25 |

**Rule of thumb:** If you want to see the code *after* chapter N, find the first ch-branch with a number > N (or `main`).

## Deviation log (book vs code)

- Infrastructure uses `AppDbContext` in `src/MyClinic.Infrastructure/Persistence/AppDbContext.cs`.
- EF Core value object documentation lives in `docs/EF-Core-ValueObject-strategies.md`.
- The chapter 14 static HTML/CSS example lives in `docs/examples/`.
- Concurrency/parallelism/algorithm examples live in `samples/`.

## License

The code in this repository is released under the **MIT License** (see `LICENSE`). That means you are free to clone, modify, use and distribute the code — including in commercial products — as long as the copyright notice is preserved.

> **Note:** The MIT license covers *only the code in this repository*. The textbook *Software That Lasts* (manuscript, chapters, exercises, appendices) is separately copyrighted © 2026 Kaj Bromose, all rights reserved, and is published via Bromose Publishing on LeanPub. Buying the book is not a prerequisite for using the code.

## Architecture

```
MyClinic/
├── src/
│   ├── MyClinic.Domain/            # Entities, Value Objects — NO dependencies
│   │   ├── AggregateRoot.cs         #   Base classes: Entity → AggregateRoot
│   │   ├── Entities/
│   │   │   ├── Consultation.cs      #   Aggregate Root — factory method Create()
│   │   │   ├── Patient.cs           #   Aggregate Root
│   │   │   ├── Practitioner.cs         #   Aggregate Root
│   │   │   └── TreatmentType.cs   #   Aggregate Root
│   │   ├── ValueObjects/
│   │   │   └── TimeSlot.cs      #   Value Object (record) — NOT an aggregate root
│   │   ├── Enums/
│   │   │   └── ConsultationStatus.cs  # Enum — NOT an aggregate root
│   │   └── Exceptions/
│   │       ├── DomainException.cs
│   │       └── NotFoundException.cs
│   │
│   ├── MyClinic.Facade/            # Interfaces + DTOs only — NO implementation
│   ├── MyClinic.UseCases/          # Use Case classes + Repository interfaces
│   ├── MyClinic.Infrastructure/    # EF Core, Repositories, Query Handlers, SeedData
│   ├── MyClinic.Api/               # ASP.NET Web API + Scalar
│   ├── MyClinic.Blazor/            # Blazor frontend (Interactive Server; Weather uses StreamRendering)
│   └── MyClinic.Console/           # Console app (menu-driven) — alternative to the API
│
└── tests/
    ├── MyClinic.Domain.Tests/      # Unit tests without mocks
    └── MyClinic.UseCases.Tests/    # Unit tests with Moq
```

## Aggregate Roots — how to identify them

An Aggregate Root is an entity that satisfies all four criteria:

| Criterion | Question to ask | Example: Patient |
|-----------|-----------------|------------------|
| **1. Own lifecycle** | Can it be created and deleted independently of others? | Yes — the patient exists independently of consultations |
| **2. Transaction boundary** | Is its data changed as one cohesive unit? | Yes — name and CPR change independently of everything else |
| **3. Own repository** | Is it fetched directly from the database via its own repository? | Yes — `IPatientRepository` |
| **4. Referenced by ID** | Do other aggregates hold only a Guid reference, NOT an object reference? | Yes — Consultation has `Guid PatientId`, not `Patient Patient` |

### Aggregate Roots in MyClinic

| Aggregate Root | Owns (Value Objects) | References (other ARs via FK) |
|----------------|----------------------|-------------------------------|
| **Consultation** | TimeSlot | Patient, Practitioner, TreatmentType (via `Guid`, not object reference) |
| **Patient** | — | — |
| **Practitioner** | — | — |
| **TreatmentType** | — | — |

### What is NOT an Aggregate Root?

| Type | Why not? |
|------|----------|
| `TimeSlot` | Value Object — no identity of its own, exists only as part of a Consultation |
| `ConsultationStatus` | Enum — a simple value, not an entity |
| `DomainException` | Exception — not an entity; lives in `MyClinic.Domain/Exceptions` |

### Class hierarchy in the code

```
Entity (abstract)              ← Has Id, Equals/GetHashCode based on identity
  └── AggregateRoot (abstract) ← Marker: "this is a transaction boundary"
        ├── Consultation
        ├── Patient
        ├── Practitioner
        └── TreatmentType
```

`Entity` and `AggregateRoot` are defined in `MyClinic.Domain/AggregateRoot.cs`.

### Visibility rule

| Type | Visibility | Rationale |
|------|------------|-----------|
| Aggregate Root | `public` | The entry point of the aggregate — must be accessible to Use Cases and Infrastructure |
| Non-root Entity | `internal` | Lives inside an aggregate — accessed only via the Aggregate Root |
| Value Object | `public` | Immutable value — can safely be shared (e.g. TimeSlot in DTO mapping) |

MyClinic has no non-root entities, but the rule matters in larger domains. Example: If `Consultation` had a `ConsultationLine` entity, it would be `internal` — the outside world would never create or fetch it directly, only via `Consultation`.

## Dependency Rule

| Layer           | May reference             | Must NOT reference     |
|-----------------|---------------------------|------------------------|
| Domain          | Nothing                   | Everything else        |
| Facade          | Nothing                   | Everything else        |
| Use Case        | Domain, Facade            | Infrastructure         |
| Infrastructure  | Facade, Use Case, Domain  | –                      |
| Api             | Facade, Infrastructure    | Domain (only via DI)   |

## Design decision: factory method for overlap validation

Booking overlap is a **general business rule** — it applies regardless of which use case
creates a consultation. That is why it is enforced in the domain, not in the Use Case layer.

`Consultation.Create()` is a **static factory method** and the only way to
create a consultation (the constructor is private):

```csharp
var consultation = Consultation.Create(
    time, treatmentType, patient, practitioner,
    eksisterendeForPatient, existingForPractitioner);
```

## Prerequisites

- .NET 10 SDK
- (Optional) SQL Server 2025 / Azure SQL for `ToJson()` with the `json` data type

## Run the project

**Blazor (default startup in `MyClinic.slnx`):**

```bash
dotnet run --project src/MyClinic.Blazor/MyClinic.Blazor.csproj
```

Frontend routes: `/`, `/masterData`, `/consultations`, `/create-consultation`, `/complete-consultation`, `/cancel-consultation`, `/counter`, `/weather`, `/not-found`, `/Error` (error page).

### Blazor Interactive Server (.NET 10)

**MasterData, consultations and consultation actions** (`MasterData`, `Consultations`, `CreateConsultation`, `CompleteConsultation`, `CancelConsultation`) use **Interactive Server without prerendering**:

```razor
@rendermode @(new InteractiveServerRenderMode(prerender: false))
```

This avoids the typical problems with scoped services and data fetching during prerendering.

**`Home`** and **`Counter`** use the short form `@rendermode InteractiveServer` (same render mode family, but without an explicit `prerender: false` in the code).

**`Weather`** (`/weather`) uses **`[StreamRendering]`** — not Interactive Server.

Lists fetched in `OnInitializedAsync` on the data pages above are marked with **`[PersistentState]`** and assigned with the null-coalescing assignment operator (`??=`), so naming matches the domain and hydration can reuse persisted state where supported:

```razor
[PersistentState]
public IReadOnlyList<PatientDto>? Patients { get; set; }

protected override async Task OnInitializedAsync()
{
    Patients ??= await PatientQueries.GetAllAsync();
    // ...
}
```

**Naming:** Use PascalCase for properties (as in MasterData). The page `Consultations.razor` cannot have a property named `Consultations` (same name as the generated component class → CS0542); use e.g. `TheConsultations` instead.

### Infrastructure note

`AddInfrastructure` exists in two variants in `DependencyInjection.cs`. The Blazor and Api hosts typically call `AddInfrastructure(builder.Configuration)` in `Program.cs`.

1. **`AddInfrastructure(IConfiguration)`** — reads `ConnectionStrings:MyClinicDb`. If the string is set, it delegates to variant (2) with `UseSqlServer` (so the EF debug logging described below applies). If the string is empty, SQLite in-memory is registered with an open `SqliteConnection` as a singleton and `AddDbContext<AppDbContext>((serviceProvider, options) => options.UseSqlite(...))` — **without** `LogTo` / `EnableSensitiveDataLogging` / `EnableDetailedErrors`.

2. **`AddInfrastructure(Action<DbContextOptionsBuilder> configureDb)`** — `AddDbContext<AppDbContext>(options => { ... })` which **first** sets `LogTo(Console.WriteLine)`, `EnableSensitiveDataLogging()` and `EnableDetailedErrors()`, and **then** calls `configureDb(options)` (e.g. `UseSqlServer` from variant 1 or `UseSqlServer` from the Console app's `Program.cs`).

### Database: SQLite in-memory (test) and SQL Server (production)

**Testing and quick demos (Blazor and Api without a configured connection string)**  
The default `appsettings` for Blazor and Api contain **no** `ConnectionStrings:MyClinicDb`. In that case `AddInfrastructure(IConfiguration)` automatically chooses **SQLite in-memory** (`DataSource=:memory:`). An open `SqliteConnection` is registered as a **singleton**, so all `AppDbContext` instances (across scopes) share the **same** in-memory database — otherwise every scope would get its own empty database.

At startup both the Blazor and Api `Program.cs` call `SeedData.Initialize(db)`, which first calls `Database.EnsureCreated()` and then populates master data, **only if** no rows exist already. Data does **not** survive a process restart; each run of the app starts with a fresh in-memory schema (and seeding when the database is empty). This branch does **not** have the extended EF Core console logging (see infrastructure note item 1).

**Production and local development against SQL Server**  
Set `ConnectionStrings:MyClinicDb` to a valid SQL Server connection string, for example in `appsettings.Development.json` / `appsettings.Production.json`, via **dotnet user-secrets**, or with the environment variable `ConnectionStrings__MyClinicDb` (Azure App Service and similar platforms often use the latter). `UseSqlServer` is then used through variant (2), including `LogTo` and detailed EF logging as in the code today — handy during development, but in **production** you should normally control logging and avoid sensitive SQL details in logs (an operations and security concern, not something the demo handles for you).

**The Console app** follows a different pattern: it calls `AddInfrastructure(options => options.UseSqlServer(...))` directly with a connection string in `Program.cs` — useful as a reference for "always SQL Server", but in real production connection strings should come from configuration or a secret store (e.g. Key Vault, user secrets), not from source code.

See also the prerequisites about optional SQL Server for `ToJson()` with the `json` data type in the domain model.

**API:**

```bash
dotnet run --project src/MyClinic.Api/MyClinic.Api.csproj
```

Open the Scalar UI: `https://localhost:7001/scalar/v1`

**Console (menu-driven):**

```bash
dotnet run --project src/MyClinic.Console/MyClinic.Console.csproj
```

Menu (numbers in the console): 1 Show masterData, 2 Show consultations, 3 Create consultation, 4 Complete consultation, 5 Cancel consultation, 0 Exit.

**Build the entire solution:**

```bash
dotnet build MyClinic.slnx
```

## Test workflow in Scalar

1. `GET /api/masterData/patients` → note a patient ID
2. `GET /api/masterData/practitioners` → note a practitioner ID
3. `GET /api/masterData/treatmenttypes` → note a treatmentType ID
4. `POST /api/consultations` → create a booking with the IDs
5. `GET /api/consultations` → see the booking
6. Try creating an overlapping booking → see the DomainException

## Run the tests

```bash
dotnet test
```

## Key principles demonstrated

- **Three hosts**: Blazor (UI), API (HTTP) and Console (menu) share the same DI, Use Cases and Infrastructure
- **Blazor**: MasterData/consultation pages with `InteractiveServerRenderMode(prerender: false)`; `Home`/`Counter` with `InteractiveServer`; list DTOs with `[PersistentState]` and `??=` where data is fetched in `OnInitializedAsync`
- **Entity / AggregateRoot base classes**: Explicit marking of domain roles
- **4 identified Aggregate Roots**: Consultation, Patient, Practitioner, TreatmentType
- **Static factory method**: `Consultation.Create()` enforces overlap as a general business rule
- **Value Objects**: `TimeSlot` as a `record` — owned by Consultation, no lifecycle of its own
- **CQS**: Commands (Use Cases) return `Task`, Queries return DTOs
- **Facade layer**: Interfaces and DTOs only — no implementation
- **EF Core 10**: `ComplexProperty` + `ToJson()` for Value Objects
- **Repository per Aggregate Root**: `SaveAsync()` = `SaveChangesAsync()` (no `Update()`!)
- **Query Handlers**: `AsNoTracking()` + `.Select()` for performance
- **Testability**: Domain is tested without mocks, Use Cases are tested with Moq
