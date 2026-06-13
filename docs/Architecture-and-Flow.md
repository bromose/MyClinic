# MyClinic — Architecture and Flow

> A pedagogical walkthrough of the example project. The purpose is to give students a unified overview of how **OOP**, **SOLID**, **Clean Architecture**, **CQS**, **DDD** (with **Aggregate Root**) and **Blazor** work together to produce maintainable, high-quality code.

Read the document in the order the sections are presented:

1. First the project's **structure** is explained with text and **C4 diagrams** (context → container → component).
2. Then follows a **flow walkthrough** with **sequence diagrams** showing exactly how a command travels from the Blazor frontend down to the database — and how a query travels the other way up.

---

## 1. Structural overview

### 1.1 What problem does the architecture solve?

The central challenge in any business system is that **business rules must be changeable independently of UI and persistence** — and vice versa. In MyClinic the business rule is, for example: *"A patient must not have two overlapping consultations"*. That rule must hold whether we access the system via Blazor, a REST API, a Console app or a future mobile client.

We solve it with four core disciplines from DDD/Clean Architecture:

- **Layering** — the code is split into layers where dependencies only point inward toward the domain.
- **Aggregate Root** — `Consultation` owns its own business rules. The rules cannot be bypassed.
- **CQS** — commands (write) and queries (read) are separated and use different ports into the system.
- **Dependency Inversion** — higher layers define interfaces, lower layers implement them.

### 1.2 Project structure (folder level)

```
src/
├── MyClinic.Domain          ← Business rules. No dependencies.
├── MyClinic.Facade          ← Ports (interfaces) + DTOs. No dependencies beyond Domain.
├── MyClinic.UseCases        ← Application services (command side). Depends on Domain + Facade.
├── MyClinic.Infrastructure  ← EF Core, repositories, query handlers. Depends on all of the above.
├── MyClinic.Blazor          ← Server-side Blazor UI (frontend).
├── MyClinic.Api             ← REST API (alternative frontend).
└── MyClinic.Console         ← Console application (alternative frontend).

tests/
├── MyClinic.Domain.Tests
└── MyClinic.UseCases.Tests
```

Note that there are **three frontends** (Blazor, Api, Console). They share exactly the same domain and the same use cases. That is the whole point of Clean Architecture: the business code is reusable across delivery mechanisms.

> **Reading guide for the C4 diagrams below.** Dark blue boxes are **people/actors**. Medium blue boxes are **systems or containers**. Light blue boxes are **components** (assemblies/projects). The grey cylinder represents **external dependencies** — typically the database. Solid arrows are dependencies pointing in the same direction as the call (client calls server). Dashed arrows mean "implements" — they show **dependency inversion**, where the inner contract is owned by the layer the arrow points to, and the outer layer adapts to it.

### 1.3 C4 — Level 1: System Context

C4 level 1 shows the system as a **black box** and who and what it talks to. Note that the database lies **outside** the system boundary — it is an external dependency that we merely integrate with via EF Core. This illustrates an important point in Clean Architecture: the database is a **detail**, not part of the business system.

```mermaid
flowchart LR
    practitioner["<b>Practitioner / Reception</b><br/><i>[Person]</i><br/>Creates, completes and<br/>cancels consultations"]
    integrator["<b>External system</b><br/><i>[Person]</i><br/>Accesses the API<br/>programmatically"]

    myclinic["<b>MyClinic</b><br/><i>[Software System]</i><br/>The clinic's booking system"]

    db[("<b>Database</b><br/><i>[External System]</i><br/>SQL Server / SQLite")]

    practitioner -->|"Uses via browser"| myclinic
    integrator -->|"Calls REST API"| myclinic
    myclinic -->|"Reads/writes<br/>via EF Core"| db

    classDef person fill:#08427B,stroke:#052E5A,color:#fff
    classDef system fill:#1168BD,stroke:#0B4884,color:#fff
    classDef external fill:#999999,stroke:#6B6B6B,color:#fff
    class practitioner,integrator person
    class myclinic system
    class db external
```

At this level only one question matters: *What is the system's responsibility, who talks to it, and which external systems does it depend on?* The implementation is irrelevant here.

### 1.4 C4 — Level 2: Container

C4 level 2 zooms into the system and shows the **deployable units** it consists of. Each "container" is typically one process — or a code core that gets packaged into a process.

In MyClinic there are three frontends (Blazor, REST API, Console), and they all share **MyClinic Core** — the common core consisting of `Facade`, `UseCases`, `Domain` and `Infrastructure`. The core is **not** a standalone process; it is deployed into each frontend as libraries (assemblies). But logically it is the same core that solves the business tasks, regardless of which frontend the user arrives from.

```mermaid
flowchart LR
    practitioner["<b>Practitioner</b><br/><i>[Person]</i>"]
    integrator["<b>External system</b><br/><i>[Person]</i>"]

    subgraph myclinic["MyClinic System"]
        direction LR
        subgraph frontends["Frontends"]
            direction TB
            blazor["<b>Blazor Server</b><br/><i>[Container:<br/>ASP.NET Core / Blazor]</i><br/>Server-side rendered UI"]
            api["<b>REST API</b><br/><i>[Container:<br/>ASP.NET Core Web API]</i><br/>HTTP endpoints"]
            console["<b>Console App</b><br/><i>[Container:<br/>.NET Console]</i><br/>Demo / scripting"]
        end
        core["<b>MyClinic Core</b><br/><i>[Container:<br/>.NET class libraries]</i><br/>Facade + Domain +<br/>UseCases + Infrastructure"]
    end

    db[("<b>Database</b><br/><i>[External System]</i><br/>SQL Server / SQLite")]

    practitioner -->|"HTTPS<br/>SignalR"| blazor
    integrator -->|"HTTPS<br/>JSON"| api
    blazor -->|"DI"| core
    api -->|"DI"| core
    console -->|"DI"| core
    core -->|"EF Core"| db

    classDef person fill:#08427B,stroke:#052E5A,color:#fff
    classDef container fill:#1168BD,stroke:#0B4884,color:#fff
    classDef coreContainer fill:#0B4884,stroke:#052E5A,color:#fff
    classDef external fill:#999999,stroke:#6B6B6B,color:#fff
    class practitioner,integrator person
    class blazor,api,console container
    class core coreContainer
    class db external
```

The point: all three frontends reuse **MyClinic Core**. The frontend is reduced to translating input (HTTP request, form, command line) into a call down into the core — and translating the result back. If we switch databases, only the Infrastructure layer *inside* Core changes. If we add a new frontend, we don't touch Core at all.

### 1.5 C4 — Level 3: Component (the Clean Architecture layers)

C4 level 3 zooms into the **MyClinic Core** container and shows the logical components (assemblies/projects) it consists of. The frontend — shown here as Blazor — is included in the diagram to illustrate the entry point, but the core itself is the four layers in the middle. The direction of the arrows reflects the **Dependency Rule**: dependencies always point inward toward the domain, and the database lies outside the core.

```mermaid
flowchart LR
    blazor["<b>MyClinic.Blazor</b><br/><i>[Component:<br/>Razor Components]</i><br/>Pages + form models"]

    subgraph core["MyClinic Core"]
        direction LR
        subgraph appcore["Application Core"]
            direction TB
            facade["<b>MyClinic.Facade</b><br/><i>[Interfaces + DTOs]</i><br/>Ports into the system"]
            usecases["<b>MyClinic.UseCases</b><br/><i>[Application Services]</i><br/>Orchestrates flow"]
            domain["<b>MyClinic.Domain</b><br/><i>[Aggregates + VOs]</i><br/>Business rules"]
        end
        infra["<b>MyClinic.Infrastructure</b><br/><i>[EF Core +<br/>Repositories +<br/>Query Handlers]</i><br/>Implements ports"]
    end

    db[("<b>Database</b><br/><i>[External System]</i><br/>SQL Server / SQLite")]

    blazor -->|"uses<br/>interfaces"| facade
    usecases -.->|"implements<br/>use cases"| facade
    usecases -->|"uses<br/>aggregates"| domain
    infra -.->|"implements<br/>queries"| facade
    infra -.->|"implements<br/>IRepositories"| usecases
    infra -->|"maps<br/>aggregates"| domain
    infra -->|"EF Core"| db

    classDef external fill:#999999,stroke:#6B6B6B,color:#fff
    classDef component fill:#85BBF0,stroke:#5D82A8,color:#000
    classDef infraComp fill:#438DCA,stroke:#2F6493,color:#fff
    class blazor,db external
    class facade,usecases,domain component
    class infra infraComp
```

#### Layer responsibilities — brief summary

| Layer | Responsibility | May depend on |
|---|---|---|
| **Domain** | Business rules. Aggregates, Value Objects, domain exceptions. | Nothing. |
| **Facade** | Ports (interfaces) + DTOs that the outside world uses. | Domain. |
| **UseCases** | Orchestration of a business flow. Fetches an aggregate, calls a method on it, saves. | Domain, Facade. |
| **Infrastructure** | EF Core, repositories, query handlers, DI registration. | Domain, Facade, UseCases. |
| **Blazor / Api / Console** | Delivery: UI or HTTP. Takes input, calls a use case or query, shows the result. | Facade. (The composition root may also know Infrastructure for DI.) |

> **Note the SOLID connection** — this layering is pure *Dependency Inversion*. The use case layer owns `IConsultationRepository`, and Infrastructure implements it. The domain dictates the contract, and the database conforms to the domain — not the other way around.

### 1.6 CQS — command vs. query

In MyClinic the read and write sides are separated **both in contract and in implementation**:

- **The write side (Commands)** goes through `IXxxUseCase` → fetches an aggregate via `IXxxRepository` → calls a method on the aggregate → saves.
- **The read side (Queries)** goes through `IXxxQueries` → projects directly from `AppDbContext` into DTOs.

The read side thus **bypasses the aggregates**. That is deliberate: queries should be cheap, able to join across tables, and return exactly the fields the UI needs. Forcing a query through an aggregate would be pseudo-purity.

```mermaid
flowchart LR
    subgraph Frontend
        UI[Blazor Page]
    end
    subgraph Application
        UC[ICreateConsultationUseCase]
        Q[IConsultationQueries]
    end
    subgraph Domain
        AR[Consultation - Aggregate Root]
    end
    subgraph Infrastructure
        Repo[ConsultationRepository]
        QH[ConsultationQueriesImpl]
        DB[(AppDbContext)]
    end

    UI -- "Command: Create/Complete/Cancel" --> UC
    UC --> AR
    UC --> Repo
    Repo --> DB

    UI -- "Query: GetAll/Get" --> Q
    Q --> QH
    QH --> DB
```

### 1.7 DDD — Aggregate Root in practice

`Consultation` is an **Aggregate Root**. According to `AggregateRoot.cs` that means four things:

1. **Own lifecycle** — created and completed independently.
2. **Transaction boundary** — status, note and time slot are changed as one unit (`SaveChanges()`).
3. **Own repository** — `IConsultationRepository`.
4. **Referenced by ID** — other aggregates hold only a `Guid`, not an object reference.

Concretely, rule #4 means that `Consultation` has `PatientId`, `PractitionerId`, `TreatmentTypeId` — **not** `Patient Patient { get; }`. This prevents the programmer from navigating across aggregate boundaries and thereby leaking invariants.

The Aggregate Root's most important watchdog is the **factory method + private constructor**:

```csharp
private Consultation(...)         // no one can call new Consultation(...)
public static Consultation Create(...)  // everyone must come through here
{
    var k = new Consultation(...);
    k.ValiderIngenOverlap(...);   // the overlap rule cannot be bypassed
    return k;
}
```

No matter which use case, frontend, or test creates a consultation, the overlap check always runs — because this is the only place the object can be created.

`TimeSlot`, by comparison, is a **Value Object**: no identity, immutable (`record`), compared by value.

---

## 2. Flow through the system

In this section we follow the data stream from the Blazor page down through the layers. We walk through four flows:

1. **Read flow** — show the list of consultations (query).
2. **Write flow** — create a new consultation (command with aggregate validation).
3. **Write flow** — complete a consultation (command that mutates an existing aggregate).
4. **Write flow** — cancel a consultation.

### 2.1 Read flow: show all consultations

The user navigates to `/consultations`. The page `Consultations.razor` injects `IConsultationQueries` and calls `GetAllAsync()` in `OnInitializedAsync`. The result is an `IReadOnlyList<ConsultationDto>` bound directly into the `ConsultationTable` component.

Note that we hit **neither** the use case layer nor the domain on the read side — that is CQS in practice.

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant P as Consultations.razor
    participant T as ConsultationTable.razor
    participant Q as IConsultationQueries
    participant QH as ConsultationQueriesImpl
    participant DB as AppDbContext (EF Core)

    U->>P: Navigate to /consultations
    activate P
    P->>Q: GetAllAsync()
    activate Q
    Q->>QH: GetAllAsync()
    activate QH
    QH->>DB: SELECT … FROM Consultations<br/>JOIN Patients, Practitioners, TreatmentTypes
    DB-->>QH: rows
    QH-->>Q: IReadOnlyList<ConsultationDto>
    deactivate QH
    Q-->>P: list of DTOs
    deactivate Q
    P->>T: <ConsultationTable Consultations="..." />
    T-->>U: HTML table
    deactivate P
```

Points worth noting:

- `AsNoTracking()` is used in the query handler — we only read, so EF should not build a change tracker.
- The DTO `ConsultationDto` contains `PatientName`, `PractitionerName`, `TreatmentTypeName` as flat strings. That is **not** the domain model — it is a **read model** tailored to the UI.

### 2.2 Write flow: create consultation

The user fills in the form at `/create-consultation`. When `EditForm` validates OK, `CreateConsultationUseCase.Execute(...)` is called with a `CreateConsultationRequest`. The use case **fetches the referenced aggregates** to validate that they exist, fetches existing bookings for both patient and practitioner, and calls `Consultation.Create(...)` — that is where the overlap check happens. Only then is the new aggregate persisted.

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant P as CreateConsultation.razor
    participant UC as CreateConsultationUseCase
    participant BTR as ITreatmentTypeRepository
    participant PR as IPatientRepository
    participant BR as IPractitionerRepository
    participant KR as IConsultationRepository
    participant K as Consultation (Aggregate Root)
    participant DB as AppDbContext

    U->>P: Fill in form and click "Create"
    activate P
    P->>P: EditForm.OnValidSubmit
    P->>UC: Execute(CreateConsultationRequest)
    activate UC

    Note over UC: 1. Materialize references
    UC->>BTR: GetAsync(TreatmentTypeId)
    BTR-->>UC: TreatmentType
    UC->>PR: GetAsync(PatientId)
    PR-->>UC: Patient
    UC->>BR: GetAsync(PractitionerId)
    BR-->>UC: Practitioner

    Note over UC: 2. Fetch existing<br/>bookings for the overlap check
    UC->>KR: GetForPatientAsync(PatientId)
    KR-->>UC: List<Consultation>
    UC->>KR: GetForPractitionerAsync(PractitionerId)
    KR-->>UC: List<Consultation>

    Note over UC,K: 3. Business logic in the aggregate
    UC->>K: Consultation.Create(timeSlot, ids, bookings)
    activate K
    K->>K: ValiderIngenOverlap(...)
    K-->>UC: Consultation
    deactivate K

    Note over UC,DB: 4. Persist
    UC->>KR: AddAsync(consultation)
    KR->>DB: Consultations.AddAsync
    UC->>KR: SaveAsync()
    KR->>DB: SaveChangesAsync()
    DB-->>KR: ok
    KR-->>UC: ok
    UC-->>P: Task completed
    deactivate UC

    P-->>U: "Consultation created."
    deactivate P
```

#### Where does what happen?

| Step | Layer | Why exactly here? |
|---|---|---|
| Materialize references (1) | UseCase | Existence checks on foreign aggregates do not belong in `Consultation` — it only knows about `Guid`s. |
| Overlap check (3) | Domain | It is a *business rule*. It belongs close to the data it protects, so no one can bypass it. |
| Persistence (4) | Infrastructure (via the repository interface) | The use case does not know EF Core — it knows `IConsultationRepository`. |

#### Error handling

- `NotFoundException` is thrown if a referenced aggregate does not exist (use case layer).
- `DomainException` is thrown on overlap or an invalid timeSlot (domain layer).
- Both are caught in the Razor page's `try/catch` and shown as the `_fejl` text in the UI.

### 2.3 Write flow: complete consultation

A considerably shorter flow, because the business rule ("cannot complete an already completed consultation, a note must be provided") lives inside the aggregate itself on the method `Complete(note)`.

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant P as CompleteConsultation.razor
    participant Q as IConsultationQueries
    participant UC as CompleteConsultationUseCase
    participant KR as IConsultationRepository
    participant K as Consultation
    participant DB as AppDbContext

    Note over P,Q: Page load — show options
    U->>P: Navigate to /complete-consultation
    P->>Q: GetAllAsync()
    Q-->>P: list of active consultations
    P-->>U: Form with dropdown + note

    Note over U,DB: Submit
    U->>P: Select consultation, write note, "Complete"
    P->>UC: Execute(CompleteConsultationRequest)
    activate UC
    UC->>KR: GetAsync(id)
    KR->>DB: SELECT … WHERE Id = @id
    DB-->>KR: row
    KR-->>UC: Consultation (tracked by EF)
    UC->>K: Complete(note)
    activate K
    K->>K: Validate note<br/>Set Status = Completed
    deactivate K
    UC->>KR: SaveAsync()
    KR->>DB: SaveChangesAsync()
    DB-->>KR: ok
    UC-->>P: ok
    deactivate UC
    P-->>U: "Consultation completed."
```

> **Note:** The repository has **no** `Update` method. It is not needed — EF Core's change tracker automatically registers that `Status` and `Note` have changed on an entity that was fetched via `GetAsync`. `SaveChangesAsync` sends the appropriate `UPDATE`. This detail is worth highlighting for students, because it illustrates that the "Unit of Work" pattern is baked into EF — we do not have to implement it ourselves.

### 2.4 Write flow: cancel consultation

Almost identical to the complete flow, just with less data:

```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant P as CancelConsultation.razor
    participant UC as CancelConsultationUseCase
    participant KR as IConsultationRepository
    participant K as Consultation
    participant DB as AppDbContext

    U->>P: Select consultation, "Cancel"
    P->>UC: Execute(CancelConsultationRequest)
    activate UC
    UC->>KR: GetAsync(id)
    KR->>DB: SELECT
    DB-->>KR: row
    KR-->>UC: Consultation
    UC->>K: Cancel()
    activate K
    K->>K: Check status<br/>Set Status = Cancelled
    deactivate K
    UC->>KR: SaveAsync()
    KR->>DB: SaveChangesAsync()
    DB-->>KR: ok
    UC-->>P: ok
    deactivate UC
    P-->>U: "Consultation cancelled."
```

The difference from the complete flow is that `Cancel()` takes no input — it uses only the aggregate's own state to validate that the status transition is legal (`if (Status == Completed) throw …`).

---

## 3. The connection to SOLID

Finally, a brief mapping of how the code concretely reflects the SOLID principles — so students can recognize them in the source code:

- **S — Single Responsibility:** Each use case class does one thing (`CreateConsultationUseCase` creates; `CompleteConsultationUseCase` completes). Repositories only do data access. The aggregate only protects its invariants.
- **O — Open/Closed:** We can add a new use case (e.g. `RescheduleConsultationUseCase`) without changing existing code. We can add a new frontend without touching Domain or UseCases.
- **L — Liskov Substitution:** All implementations of `IConsultationRepository` must behave identically from the use case's point of view. The EF version and a possible future in-memory test double are interchangeable.
- **I — Interface Segregation:** Read and write ports are separated (`IConsultationQueries` vs. `IConsultationRepository`). Each use case has its own narrow interface (`ICreateConsultationUseCase`).
- **D — Dependency Inversion:** The UseCases layer defines `IConsultationRepository`; Infrastructure implements it. That is the **opposite** of what you would instinctively do, and it is exactly what makes the domain independent of the database.

---

## 4. Suggested exercises

To test the students' understanding — tasks in increasing order of difficulty:

1. **Explain the arrow** — point to the arrow in the C4 component diagram from `MyClinic.Infrastructure` to `MyClinic.UseCases`. Why does it point in this direction, and not the opposite?
2. **Add a new invariant** — implement the rule "*a consultation may last at most 2 hours*". Where in the code do you place the rule, and why?
3. **Trace the error** — call `Consultation.Create` with `To = From`. Where in the call chain is the exception thrown? Why exactly there?
4. **Add a new use case** — a `RescheduleConsultationUseCase` that changes the time slot of an existing consultation. Which files need to change? Sketch the flow as a sequence diagram.
5. **Discuss the CQS boundary** — why may a query join directly against the `Patient` table, while a use case must not navigate from `Consultation` to `Patient`?
