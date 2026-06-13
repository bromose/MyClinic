# ADR 0001 — Aggregates are referenced via Guid, not via object references

| | |
|---|---|
| **Status** | Accepted |
| **Date** | 2026-04-29 |
| **Decider** | The architecture team (example) |
| **Affected code** | `MyClinic.Domain.Entities.Consultation`, all Aggregate Roots, `ConsultationRepository`, `AppDbContext` |

## 1. Context

In MyClinic we have several domain objects that relate to one another:

- A **Consultation** has a patient, a practitioner and a treatment type.
- **Patient**, **Practitioner** and **TreatmentType** each have their own independent lifecycle, their own repository, and are identified as **Aggregate Roots** according to the four criteria in `AggregateRoot.cs` (own lifecycle, transaction boundary, own repository, referenced by ID).

We need to decide how a `Consultation` should reference these other aggregates in the domain code itself. There are two common options:

**A. Object references (navigation properties).** `Consultation` has fields such as `public Patient Patient { get; }`, `public Practitioner Practitioner { get; }` etc. This is the classic EF Core approach and what students first encounter in most textbook examples.

**B. ID references.** `Consultation` has fields such as `public Guid PatientId { get; }`, `public Guid PractitionerId { get; }` etc. When a use case needs the patient's name, it fetches the Patient aggregate explicitly via `IPatientRepository`.

The decision affects the shape of the domain model, how use cases are written, how EF Core mapping is done, and what our read side (queries) looks like. It is therefore worth documenting.

### 1.1 Drivers

We prioritize — in order:

1. **Enforcing aggregate boundaries.** A business rule must not be bypassable by navigating from one aggregate into another and calling something on it.
2. **A clear transaction boundary.** One aggregate = one transaction. If we can touch another aggregate from inside an aggregate, it becomes unclear which changes are saved as one unit.
3. **Reuse in non-EF contexts.** The domain must be testable without EF Core and potentially usable with other persistence mechanisms.
4. **Pedagogical clarity.** Students should be able to read the domain code and understand the rules without consulting a database or a lazy load.

## 2. Decision

**Other Aggregate Roots are always referenced via `Guid` properties — never via object references.**

Concretely, this means:

```csharp
public class Consultation : AggregateRoot
{
    public Guid TreatmentTypeId { get; private set; }   // ✅
    public Guid PatientId        { get; private set; }    // ✅
    public Guid PractitionerId      { get; private set; }    // ✅

    // public Patient Patient { get; private set; }       // ❌ not allowed
}
```

Consequences in the other layers:

- **Domain.** Aggregate Roots contain only `Guid` FKs to other aggregates. Value Objects (e.g. `TimeSlot`), on the other hand, are owned directly by the aggregate and remain "real" objects.
- **UseCases.** When a use case needs to validate that a referenced entity exists, it does so explicitly via the relevant repository — e.g. `_patientRepo.GetAsync(request.PatientId)` in `CreateConsultationUseCase`.
- **Infrastructure.** `AppDbContext.OnModelCreating` maps only `Guid` FKs as ordinary columns. There are no `HasOne(...).WithMany(...)` configurations between aggregates.
- **Queries.** `ConsultationQueriesImpl` joins manually between tables via subqueries on `Guid` to bring e.g. `PatientName` into `ConsultationDto`. This is deliberate — the read side is free to flatten data (CQS).

## 3. Consequences

### 3.1 Positive

- **Aggregate boundaries cannot be bypassed.** It is literally impossible to write `consultation.Patient.Suspend()` — there is no `Patient` property to navigate into. The business rules on `Patient` must go through its own use case and repository, where invariants and permissions can be enforced in one place.
- **Transactions are clear.** A `Consultation` transaction can only change `Consultation` data. If you also want to update `Patient`, it requires a separate use case and deliberate coordination.
- **The domain is testable without EF Core.** The unit tests in `MyClinic.Domain.Tests` can instantiate `Consultation` directly without a DbContext, because there are no navigation properties to build up.
- **No N+1 surprises from lazy loading.** We cannot accidentally trigger a database round trip by reading a property on a domain object.
- **EF mapping stays simple.** `AppDbContext.OnModelCreating` does not have to configure complicated relations between aggregates. Each aggregate stands on its own.

### 3.2 Negative

- **More boilerplate in use cases.** Use cases must explicitly fetch referenced aggregates to validate existence, as `CreateConsultationUseCase.Execute` does with three separate repository calls at the start of the method. This is deliberate, but it is more lines of code than a navigation-property-based design.
- **The read side becomes "manual".** `ConsultationQueriesImpl` must itself build JOIN-like subqueries in LINQ to flatten `PatientName`, `PractitionerName` etc. into its DTO. With navigation properties we could use `Include` directly.
- **No referential integrity at the database level by default.** Since there are no navigation properties, EF does not set up FK constraints automatically. We have to configure them ourselves via `HasOne().HasForeignKey()` if we want referential integrity in the database — otherwise a `Consultation` pointing at a deleted `Patient` can end up as a "dangling pointer".
- **Higher cognitive threshold for beginners.** Students who learned EF Core through standard tutorials have to get used to relations not materializing automatically.

### 3.3 Neutral

- The pattern requires **one repository per aggregate**. We already decided that independently, so it is not an extra cost.
- The pattern is consistent with how distributed systems (microservices) reference across services — there you only have IDs anyway, because there is no shared database. This ADR thus prepares the domain code for a possible future split into multiple services.

## 4. Alternatives considered

### Alternative 1: Object references with EF navigation properties

**Description.** `Consultation` has `public Patient Patient { get; private set; }`. EF maps it automatically via the FK `PatientId` (shadow property or explicit). In code you can write `consultation.Patient.Name`.

**Why not chosen:**

- The fundamental DDD rule about aggregate boundaries is hard to enforce. Even if the property is marked `private set`, a developer can still read `consultation.Patient` and call methods on it. Invariants thereby leak between aggregates.
- Lazy loading can cause unintended database calls far away from the place where the code appears to read data — bad pedagogy for students who are just learning about performance.
- Testing a use case requires instantiating a full graph of related objects, which makes tests brittle and tied to the EF implementation.

### Alternative 2: Hybrid — object references only within the same aggregate

**Description.** We allow object references within one aggregate (an aggregate root and its *internal* entities), but forbid them across aggregate boundaries.

**Why not chosen:**

- In MyClinic we currently have no aggregates with multiple internal entities — `Consultation` only has a `TimeSlot` (Value Object). The rule would be pure theory with no practical application in this codebase.
- If we later get an aggregate with internal entities (e.g. a `TreatmentPlan` with `TreatmentStep`s), we can extend the ADR at that time. We don't have to open up for the hybrid now.

### Alternative 3: Domain model without the aggregate concept (anemic model)

**Description.** Drop the whole DDD mindset and use entities with `public` setters and services that manipulate them.

**Why not chosen:**

- That is exactly the anti-pattern (anemic domain model) that this project's pedagogical purpose is to show an alternative to. Business rules would spread out across use cases, and the overlap check would not be protected by a factory method.

## 5. Example — how the decision is used in practice

### 5.1 Consultation references only via ID

```csharp
public class Consultation : AggregateRoot
{
    public TimeSlot Time        { get; private set; }   // Value Object — direct ownership
    public Guid         TreatmentTypeId { get; private set; }   // other aggregate — ID only
    public Guid         PatientId         { get; private set; }   // other aggregate — ID only
    public Guid         PractitionerId       { get; private set; }   // other aggregate — ID only
    // …
}
```

### 5.2 The use case verifies existence explicitly

```csharp
public async Task Execute(CreateConsultationRequest request)
{
    _ = await _treatmentTypeRepo.GetAsync(request.TreatmentTypeId)
        ?? throw new NotFoundException("Treatment type not found.");
    _ = await _patientRepo.GetAsync(request.PatientId)
        ?? throw new NotFoundException("Patient not found.");
    _ = await _practitionerRepo.GetAsync(request.PractitionerId)
        ?? throw new NotFoundException("Practitioner not found.");

    // … and on to Consultation.Create(...) as usual
}
```

### 5.3 The read side joins on its own

```csharp
return await _db.Consultations
    .AsNoTracking()
    .Select(k => new ConsultationDto(
        k.Id,
        k.Time.From,
        k.Time.To,
        k.PatientId,
        _db.Patients.Where(p => p.Id == k.PatientId)
                     .Select(p => p.Name).FirstOrDefault() ?? "",
        // … etc.
    ))
    .ToListAsync();
```

## 6. Follow-up and open questions

- **Referential integrity.** When we move away from in-memory SQLite to SQL Server in production, we should add explicit FK constraints to the columns `TreatmentTypeId`, `PatientId`, `PractitionerId`, so the database prevents dangling references. This does not depend on this decision; it is merely a consequence that must be handled.
- **Deletion of referenced aggregates.** We have not yet decided what happens if a patient is deleted while consultations referencing them exist. A new ADR should address this when deletion becomes a real scenario.
- **Performance on the read side.** The manual subqueries in `ConsultationQueriesImpl` are fine with few consultations. If the list grows, we should measure and consider materialized read models (denormalized tables or a projection cache). That will be the subject of a future ADR.

## 7. References

- Eric Evans: *Domain-Driven Design* — the chapter on Aggregates.
- Vaughn Vernon: *Implementing Domain-Driven Design* — chapter 10, "Aggregates", and his three rules of thumb ("Reference other aggregates by identity").
- `MyClinic.Domain.AggregateRoot` — the project's own definition of the four Aggregate Root criteria.
- `MyClinic.Domain.Entities.Consultation` — the canonical implementation of this decision in the codebase.
