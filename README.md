# MyClinic — reference-implementation til *Software der holder*

Et klinik-bookingsystem bygget med Clean Architecture, DDD, CQS og Composition Root-mønstret (`internal sealed` use case-impl + public kontrakt + DI-extension) i C# 13 / .NET 10. **MyClinic er det gennemgående eksempel i lærebogen *Software der holder — Professionel C#-udvikling med Clean Architecture, DDD og parallelisme*** (Bromose Publishing, 2026, ISBN 978-87-976951-1-1).

Bogen forklarer *hvorfor* — denne kode viser *hvordan*. Repo'et er versionsstyret med ét tag pr. kapitel (`ch-01` … `ch-25`), så du kan checke kodebasens tilstand ud som den ser ud ved hvert kapitels afslutning.

## Hvordan bruger du repo'et?

```bash
git clone https://github.com/bromose/myclinic.git
cd myclinic

# Se den færdige kodebase (alle 25 kapitler implementeret)
git checkout main

# Eller hop til en bestemt kapitel-tilstand
git checkout ch-08    # som koden ser ud efter kapitel 8 (DDD-pakke completed)
git checkout ch-12    # efter kapitel 12 (EF Core 10 introduceret)
git checkout ch-25    # færdig version (samme som main)

# Kør build og tests
dotnet build
dotnet test

# Kør én af host-applikationerne
dotnet run --project src/MyClinic.Console
dotnet run --project src/MyClinic.Api
dotnet run --project src/MyClinic.Blazor
```

> **Læs bogen først.** Repo'et er en *reference-implementation*, ikke en tutorial. Bogens kapitler introducerer koncepterne trin for trin; her ser du resultatet samlet. Hvis du ikke har bogen, så start på `leanpub.com/software-der-holder`.

## Tag-konvention

| Tag | Tilstand | Bog-kapitel |
|-----|----------|-------------|
| `ch-01` | Indkapsling, kohæsion, kobling — Consultation med `private set` + guard clauses | Kapitel 1 |
| `ch-02` | + SRP, OCP, ISP refaktorering | Kapitel 2 |
| `ch-03` | + DIP og IoC-container | Kapitel 3 |
| ... | ... | ... |
| `ch-25` | Færdig version — samme som `main` | Kapitel 25 |

Detailset tag-strategy og acceptkriterier pr. kapitel ligger i `docs/BOG-KODE-PLAN.md`.

## Baglaens tag-strategy

Tag-kæden er etableret baglæns fra den færdige tilstand:

1. `main` er baseline og tagget som `ch-25`.
2. For hvert trin oprettes `prep-ch-(N-1)` fra `ch-N`.
3. Hvert trin committes med `Forberedelse: trin baglaens mod ch-(N-1)`.
4. Committen tagges derefter som `ch-(N-1)`.

Det gør det muligt at kontrollere bogens progression i en reproducerbar kæde af commits og tags.

## Verifikation af tags

Kør enkelt-tag verifikation med:

```powershell
pwsh ./scripts/verify-tag.ps1 -TagName ch-12
```

Kør alle tags fra `ch-01` til `ch-25`:

```powershell
1..25 | ForEach-Object {
  $tag = "ch-{0:D2}" -f $_
  pwsh ./scripts/verify-tag.ps1 -TagName $tag
}
```

## Afvigelseslog (bogplan vs kode)

- Infrastructure bruger `AppDbContext` i `src/MyClinic.Infrastructure/Persistence/AppDbContext.cs` (planen refererer the name `MyClinicDbContext`).
- EF Core value object dokumentation ligger i `docs/EF-Core-ValueObject-strategies.md`.
- Kapitel 14 static HTML/CSS eksempel ligger i `docs/examples/`.
- Concurrency/parallelisme/algoritme-examples ligger i `samples/`.

## Licens

Koden i dette repository er udgivet under **MIT License** (se `LICENSE`). Det betyder at du frit kan klone, modificere, bruge og distribuere koden — også i kommercielle produkter — så længe copyright-noten bevares.

> **Bemærk:** MIT-licensen gælder *kun koden i dette repository*. Lærebogen *Software der holder* (manuskript, kapitler, øvelser, bilag) er separat copyright © 2026 Kaj Bromose, alle rettigheder forbeholdes, og udgives via Bromose Publishing på LeanPub. Køb af bogen er ikke en forudsætning for at bruge koden.

## Architecture

```
MyClinic/
├── src/
│   ├── MyClinic.Domain/            # Entities, Value Objects — INGEN afhængigheder
│   │   ├── AggregateRoot.cs         #   Base classes: Entity → AggregateRoot
│   │   ├── Entities/
│   │   │   ├── Consultation.cs      #   Aggregate Root — factory-metode Create()
│   │   │   ├── Patient.cs           #   Aggregate Root
│   │   │   ├── Practitioner.cs         #   Aggregate Root
│   │   │   └── TreatmentType.cs   #   Aggregate Root
│   │   ├── ValueObjects/
│   │   │   └── TimeSlot.cs      #   Value Object (record) — IKKE aggregate root
│   │   ├── Enums/
│   │   │   └── ConsultationStatus.cs  # Enum — IKKE aggregate root
│   │   └── Exceptions/
│   │       ├── DomainException.cs
│   │       └── NotFoundException.cs
│   │
│   ├── MyClinic.Facade/            # Kun interfaces + DTO'er — INGEN implementering
│   ├── MyClinic.UseCases/          # Use Case-klasser + Repository-interfaces
│   ├── MyClinic.Infrastructure/    # EF Core, Repositories, Query Handlers, SeedData
│   ├── MyClinic.Api/               # ASP.NET Web API + Scalar
│   ├── MyClinic.Blazor/            # Blazor frontend (Interactive Server; Weather bruger StreamRendering)
│   └── MyClinic.Console/           # Konsol-app (menu-drevet) — alternativ til API
│
└── tests/
    ├── MyClinic.Domain.Tests/      # Unit tests uden mocks
    └── MyClinic.UseCases.Tests/    # Unit tests med Moq
```

## Aggregate Roots — Sådan identificerer du dem

En Aggregate Root er en entity der opfylder alle fire kriterier:

| Kriterium | Spørgsmål at stille | Eksempel: Patient |
|-----------|---------------------|-------------------|
| **1. Egen livscyklus** | Kan den oprettes og slettes uafhængigt af andre? | Ja — patienten eksisterer uafhængigt af consultations |
| **2. Transaktionsgrænse** | Ændres dens data som én samlet enhed? | Ja — name og CPR ændres uafhængigt af alt andet |
| **3. Eget repository** | Getes den direkte fra databasen via sit eget repository? | Ja — `IPatientRepository` |
| **4. Refereres via ID** | Holder andre aggregater kun en Guid-reference, IKKE en objektreference? | Ja — Consultation har `Guid PatientId`, ikke `Patient Patient` |

### Aggregate Roots i MyClinic

| Aggregate Root | Ejer (Value Objects) | Refererer til (andre AR via FK) |
|----------------|----------------------|---------------------------------|
| **Consultation** | TimeSlot | Patient, Practitioner, TreatmentType (via `Guid`, ikke objektref) |
| **Patient** | — | — |
| **Practitioner** | — | — |
| **TreatmentType** | — | — |

### Hvad er IKKE en Aggregate Root?

| Type | Hvorfor ikke? |
|------|---------------|
| `TimeSlot` | Value Object — ingen egen identitet, eksisterer kun som del af Consultation |
| `ConsultationStatus` | Enum — en simpel value, ikke en entity |
| `DomainException` | Exception — ikke en entity; ligger i `MyClinic.Domain/Exceptions` |

### Klassehierarki i koden

```
Entity (abstract)              ← Har Id, Equals/GetHashCode baseret på identitet
  └── AggregateRoot (abstract) ← Markør: "dette er en transaktionsgrænse"
        ├── Consultation
        ├── Patient
        ├── Practitioner
        └── TreatmentType
```

`Entity` og `AggregateRoot` er defineret i `MyClinic.Domain/AggregateRoot.cs`.

### Synlighedsregel

| Type | Synlighed | Begrundelse |
|------|-----------|-------------|
| Aggregate Root | `public` | Indgangen til aggregatet — skal tilgås af Use Cases og Infrastructure |
| Non-root Entity | `internal` | Lever inden i et aggregat — tilgås kun via Aggregate Root'en |
| Value Object | `public` | Immutable value — kan trygt deles (f.eks. TimeSlot i DTO-mapping) |

MyClinic har ingen non-root entities, men reglen er vigtig i større domæner. Eksempel: Hvis `Consultation` havde en `ConsultationLinje`-entity, ville den være `internal` — omverdenen ville aldrig oprette eller hente den direkte, kun via `Consultation`.

## Dependency Rule

| Lag             | Må referere til            | Må IKKE referere til   |
|-----------------|---------------------------|------------------------|
| Domain          | Intet                     | Alt andet              |
| Facade          | Intet                     | Alt andet              |
| Use Case        | Domain, Facade            | Infrastructure         |
| Infrastructure  | Facade, Use Case, Domain  | –                      |
| Api             | Facade, Infrastructure    | Domain (kun via DI)    |

## Designbeslutning: Factory-metode for overlap-validering

Booking-overlap er en **generel forretningsregel** — den gælder uanset hvilken use case
der opretter en consultation. Derfor håndhæves den i domænet, ikke i Use Case-laget.

`Consultation.Create()` er en **static factory-metode** der er den eneste måde at
oprette en consultation på (constructoren er privat):

```csharp
var consultation = Consultation.Create(
    time, treatmentType, patient, practitioner,
    eksisterendeForPatient, existingForPractitioner);
```

## Forudsætninger

- .NET 10 SDK
- (Valgfrit) SQL Server 2025 / Azure SQL for `ToJson()` med `json` datatype

## Kør projektet

**Blazor (default startup i `MyClinic.slnx`):**

```bash
dotnet run --project src/MyClinic.Blazor/MyClinic.Blazor.csproj
```

Frontend routes: `/`, `/masterData`, `/consultations`, `/create-consultation`, `/complete-consultation`, `/cancel-consultation`, `/counter`, `/weather`, `/not-found`, `/Error` (fejlside).

### Blazor Interactive Server (.NET 10)

**MasterData, consultations og consultation-handlinger** (`MasterData`, `Consultations`, `CreateConsultation`, `CompleteConsultation`, `CancelConsultation`) bruger **Interactive Server uden prerender**:

```razor
@rendermode @(new InteractiveServerRenderMode(prerender: false))
```

Det undgår typiske problemer med scoped services og datahentning under prerender.

**`Home`** og **`Counter`** bruger den korte form `@rendermode InteractiveServer` (samme render mode-familie, men uden eksplicit `prerender: false` i koden).

**`Weather`** (`/weather`) bruger **`[StreamRendering]`** — ikke Interactive Server.

Listr der hentes i `OnInitializedAsync` på data-siderne ovenfor er markeret med **`[PersistentState]`** og tildeles med null-coalescing assignment (`??=`), så navngivning matcher domænet og hydration kan genbruge persisted state hvor det understøttes:

```razor
[PersistentState]
public IReadOnlyList<PatientDto>? Patients { get; set; }

protected override async Task OnInitializedAsync()
{
    Patients ??= await PatientQueries.GetAllAsync();
    // ...
}
```

**Namegivning:** Brug PascalCase på properties (som MasterData). Siden `Consultations.razor` kan ikke have en property der hedder `Consultations` (samme name som den genererede komponentklasse → CS0542); der bruges f.eks. `TheConsultations`.

### Infrastruktur-note

`AddInfrastructure` findes i to varianter i `DependencyInjection.cs`. Blazor- og Api-værter kalder typisk `AddInfrastructure(builder.Configuration)` i `Program.cs`.

1. **`AddInfrastructure(IConfiguration)`** — læser `ConnectionStrings:MyClinicDb`. Er strengen sat, delegeres til variant (2) med `UseSqlServer` (så EF debug-logging som nedenfor gælder). Er strengen tom, registreres SQLite in-memory med en åben `SqliteConnection` som singleton og `AddDbContext<AppDbContext>((serviceProvider, options) => options.UseSqlite(...))` — **uden** `LogTo` / `EnableSensitiveDataLogging` / `EnableDetailedErrors`.

2. **`AddInfrastructure(Action<DbContextOptionsBuilder> configureDb)`** — `AddDbContext<AppDbContext>(options => { ... })` hvor der **først** sættes `LogTo(Console.WriteLine)`, `EnableSensitiveDataLogging()` og `EnableDetailedErrors()`, og **derefter** kaldes `configureDb(options)` (fx `UseSqlServer` fra variant 1 eller `UseSqlServer` fra Console-appens `Program.cs`).

### Database: SQLite in-memory (test) og SQL Server (drift)

**Test og hurtig demo (Blazor og Api uden konfigureret connection string)**  
Standard-`appsettings` for Blazor og Api indeholder **ingen** `ConnectionStrings:MyClinicDb`. Så vælger `AddInfrastructure(IConfiguration)` automatisk **SQLite in-memory** (`DataSource=:memory:`). En åben `SqliteConnection` registreres som **singleton**, så alle `AppDbContext`-instanser (på tværs af scopes) deler **samme** in-memory database — ellers ville hver scope få sin egen tomme database.

Ved opstart kalder både Blazor- og Api-`Program.cs` `SeedData.Initialize(db)`, som først kalder `Database.EnsureCreated()` og derefter fylder masterData, **kun hvis** der ikke allerede findes rækker. Data **overlever ikke** procesgenstart; hvert app-kørsel starter med et nyt in-memory skema (og seed ved tom database). Denne gren har **ikke** den udvidede EF Core console-logging (se infrastruktur-note punkt 1).

**Drift og lokal udvikling mod SQL Server**  
Sæt `ConnectionStrings:MyClinicDb` til en gyldig SQL Server-connection string, for eksempel i `appsettings.Development.json` / `appsettings.Production.json`, via **dotnet user-secrets**, eller med miljøvariablen `ConnectionStrings__MyClinicDb` (Azure App Service og lignende bruger ofte sidstnævnte). Derefter bruges `UseSqlServer` gennem variant (2), inklusive `LogTo` og detaljeret EF-logging som i koden i dag — praktisk under udvikling, men i **produktion** bør man normalt styre logning og undgå sensitive SQL-detaljer i logs (et drift- og sikkerhedsspørgsmål frem for noget demoen retter ind for dig).

**Console-appen** følger et andet mønster: den kalder direkte `AddInfrastructure(options => options.UseSqlServer(...))` med en connection string i `Program.cs` — velegnet som reference for »altid SQL Server«, men i rigtig drift bør connection strings komme fra konfiguration eller et hemmelighedslager (fx Key Vault, user secrets), ikke fra kildekode.

Se også forudsætningerne om valgfri SQL Server for `ToJson()` med `json`-datatype i domænemodellen.

**API:**

```bash
dotnet run --project src/MyClinic.Api/MyClinic.Api.csproj
```

Åbn Scalar UI: `https://localhost:7001/scalar/v1`

**Console (menu-drevet):**

```bash
dotnet run --project src/MyClinic.Console/MyClinic.Console.csproj
```

Menu (numre i konsollen): 1 Show masterData, 2 Show consultations, 3 Create consultation, 4 Complete consultation, 5 Cancel consultation, 0 Complete.

**Byg hele løsningen:**

```bash
dotnet build MyClinic.slnx
```

## Test-workflow i Scalar

1. `GET /api/masterData/patients` → noter et patient-ID
2. `GET /api/masterData/practitioners` → noter et practitioner-ID
3. `GET /api/masterData/treatmenttypes` → noter et treatmentType-ID
4. `POST /api/consultations` → create booking med ID'erne
5. `GET /api/consultations` → se bookingen
6. Prøv at oprette en overlappende booking → se DomainException

## Kør tests

```bash
dotnet test
```

## Nøgleprincipper demonstreret

- **Tre hosts**: Blazor (UI), API (HTTP) og Console (menu) deler samme DI, Use Cases og Infrastructure
- **Blazor**: MasterData/consultation-sider med `InteractiveServerRenderMode(prerender: false)`; `Home`/`Counter` med `InteractiveServer`; liste-DTO'er med `[PersistentState]` og `??=` hvor data hentes i `OnInitializedAsync`
- **Entity / AggregateRoot base classes**: Eksplicit markering af domæneroller
- **4 identificerede Aggregate Roots**: Consultation, Patient, Practitioner, TreatmentType
- **Static factory-metode**: `Consultation.Create()` håndhæver overlap som generel forretningsregel
- **Value Objects**: `TimeSlot` som `record` — ejet af Consultation, ingen egen livscyklus
- **CQS**: Commands (Use Cases) returnerer `Task`, Queries returnerer DTO'er
- **Facade-lag**: Kun interfaces og DTO'er — ingen implementering
- **EF Core 10**: `ComplexProperty` + `ToJson()` til Value Objects
- **Repository per Aggregate Root**: `SaveAsync()` = `SaveChangesAsync()` (ingen `Update()`!)
- **Query Handlers**: `AsNoTracking()` + `.Select()` for performance
- **Testbarhed**: Domain testes uden mocks, Use Cases testes med Moq
