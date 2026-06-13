# MyClinic — Architecture og Flow

> Pædagogisk gennemgang af eksempelprojektet. Formålet er at give de studerende et samlet overblik over hvordan **OOP**, **SOLID**, **Clean Architecture**, **CQS**, **DDD** (med **Aggregate Root**) og **Blazor** spiller sammen for at skabe vedligeholdelsesvenlig kvalitetskode.

Læs gerne dokumentet i den rækkefølge afsnittene præsenteres:

1. Først forklares projektets **struktur** med tekst og **C4-diagrammer** (kontekst → container → komponent).
2. Dernæst følger en **flow-gennemgang** med **sekvensdiagrammer**, der viser præcis hvordan en kommando bevæger sig fra Blazor-frontend ned til databasen — og en query bevæger sig den anden vej op.

---

## 1. Strukturel oversigt

### 1.1 Hvilket problem løser arkitekturen?

Den centrale udfordring i et hvilket som helst forretningssystem er, at **forretningsregler skal kunne ændres uafhængigt af UI og persistens** — og omvendt. I MyClinic er forretningsreglen for eksempel: *"En patient må ikke have to overlappende consultations"*. Den regel skal være sand uanset om vi tilgår systemet via Blazor, et REST-API, en Console-app eller en fremtidig mobil-klient.

Vi løser det med fire kernedisciplinerne fra DDD/Clean Architecture:

- **Lagdeling** — koden er delt op i lag, hvor afhængighederne kun peger indad mod domænet.
- **Aggregate Root** — `Consultation` ejer sine egne forretningsregler. Reglerne kan ikke omgås.
- **CQS** — kommandoer (skriv) og queries (læs) er adskilt og bruger forskellige porte ind i systemet.
- **Dependency Inversion** — højere lag definerer interfaces, lavere lag implementerer dem.

### 1.2 Projektstruktur (mappe-niveau)

```
src/
├── MyClinic.Domain          ← Forretningsregler. Ingen afhængigheder.
├── MyClinic.Facade          ← Porte (interfaces) + DTO'er. Ingen afhængigheder ud over Domain.
├── MyClinic.UseCases        ← Application services (kommando-side). Afhænger af Domain + Facade.
├── MyClinic.Infrastructure  ← EF Core, repositories, query handlers. Afhænger af alt ovenstående.
├── MyClinic.Blazor          ← Server-side Blazor UI (frontend).
├── MyClinic.Api             ← REST-API (alternativ frontend).
└── MyClinic.Console         ← Konsol-applikation (alternativ frontend).

tests/
├── MyClinic.Domain.Tests
└── MyClinic.UseCases.Tests
```

Bemærk at der er **tre frontends** (Blazor, Api, Console). De deler præcis det samme domæne og de samme use cases. Det er hele pointen med Clean Architecture: forretningskoden er genbrugelig på tværs af leveringsmekanismer.

> **Læsevejledning til C4-diagrammerne nedenfor.** Mørkeblå kasser er **personer/aktører**. Mellemblå kasser er **systemer eller containere**. Lyseblå kasser er **komponenter** (assemblies/projekter). Den grå cylinder er **eksterne afhængigheder** — typisk databasen. Fuldt optrukne pile er afhængigheder, der peger samme vej som kaldet (klient kalder server). Stiplede pile betyder "implementerer" — de viser **dependency inversion**, hvor den indre kontrakt ejes af det lag pilen peger på, og det ydre lag tilpasser sig.

### 1.3 C4 — Niveau 1: System Context

C4 niveau 1 viser systemet som en **black box** og hvem og hvad det taler med. Bemærk at databasen ligger **uden for** systemets afgrænsning — det er en ekstern afhængighed, som vi blot integrerer med via EF Core. Det illustrerer en vigtig pointe i Clean Architecture: databasen er en **detalje**, ikke en del af forretningssystemet.

```mermaid
flowchart LR
    practitioner["<b>Practitioner / Reception</b><br/><i>[Person]</i><br/>Createter, afslutter og<br/>aflyser consultations"]
    integrator["<b>Eksternt system</b><br/><i>[Person]</i><br/>Tilgår API'et<br/>programmatisk"]

    myclinic["<b>MyClinic</b><br/><i>[Software System]</i><br/>Klinikkens bookingsystem"]

    db[("<b>Database</b><br/><i>[External System]</i><br/>SQL Server / SQLite")]

    practitioner -->|"Bruger via browser"| myclinic
    integrator -->|"Kalder REST-API"| myclinic
    myclinic -->|"Læser/skriver<br/>via EF Core"| db

    classDef person fill:#08427B,stroke:#052E5A,color:#fff
    classDef system fill:#1168BD,stroke:#0B4884,color:#fff
    classDef external fill:#999999,stroke:#6B6B6B,color:#fff
    class practitioner,integrator person
    class myclinic system
    class db external
```

På dette niveau er kun ét spørgsmål interessant: *Hvad er systemets ansvar, hvem taler med det, og hvilke eksterne systemer afhænger det af?* Implementationen er ligegyldig her.

### 1.4 C4 — Niveau 2: Container

C4 niveau 2 zoomer ind i systemet og viser hvilke **deployerbare enheder** det består af. Hver "container" er typisk én proces — eller en kodemæssig kerne der pakkes ind i en proces.

I MyClinic er der tre frontends (Blazor, REST API, Console), og de deler alle **MyClinic Core** — den fælles kerne der består af `Facade`, `UseCases`, `Domain` og `Infrastructure`. Kernen er **ikke** en selvstændig proces; den deployes ind i hver enkelt frontend som biblioteker (assemblies). Men logisk set er det den samme kerne der løser forretningsopgaverne, uanset hvilken frontend brugeren ankommer fra.

```mermaid
flowchart LR
    practitioner["<b>Practitioner</b><br/><i>[Person]</i>"]
    integrator["<b>Eksternt system</b><br/><i>[Person]</i>"]

    subgraph myclinic["MyClinic System"]
        direction LR
        subgraph frontends["Frontends"]
            direction TB
            blazor["<b>Blazor Server</b><br/><i>[Container:<br/>ASP.NET Core / Blazor]</i><br/>Server-side render UI"]
            api["<b>REST API</b><br/><i>[Container:<br/>ASP.NET Core Web API]</i><br/>HTTP-endpoints"]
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

Pointen: alle tre frontends genbruger **MyClinic Core**. Frontenden er reduceret til at oversætte input (HTTP-request, formular, kommandolinje) til et kald ned i kernen — og oversætte resultatet tilbage. Skifter vi database, ændres kun Infrastructure-laget *inde i* Core. Adder vi en ny frontend, rører vi slet ikke ved Core.

### 1.5 C4 — Niveau 3: Component (Clean Architecture-lagene)

C4 niveau 3 zoomer ind i **MyClinic Core**-containeren og viser de logiske komponenter (assemblies/projekter) den består af. Frontenden — her vist som Blazor — er taget med på diagrammet for at illustrere indgangspunktet, men selve kernen er de fire lag i midten. Pilenes retning afspejler **Dependency Rule**: afhængigheder peger altid indad mod domænet, og databasen ligger uden for kernen.

```mermaid
flowchart LR
    blazor["<b>MyClinic.Blazor</b><br/><i>[Component:<br/>Razor Components]</i><br/>Pages + form-modeller"]

    subgraph core["MyClinic Core"]
        direction LR
        subgraph appcore["Application Core"]
            direction TB
            facade["<b>MyClinic.Facade</b><br/><i>[Interfaces + DTOs]</i><br/>Porte ind i systemet"]
            usecases["<b>MyClinic.UseCases</b><br/><i>[Application Services]</i><br/>Orkestrerer flow"]
            domain["<b>MyClinic.Domain</b><br/><i>[Aggregates + VOs]</i><br/>Forretningsregler"]
        end
        infra["<b>MyClinic.Infrastructure</b><br/><i>[EF Core +<br/>Repositories +<br/>Query Handlers]</i><br/>Implementerer porte"]
    end

    db[("<b>Database</b><br/><i>[External System]</i><br/>SQL Server / SQLite")]

    blazor -->|"bruger<br/>interfaces"| facade
    usecases -.->|"implementerer<br/>use cases"| facade
    usecases -->|"bruger<br/>aggregates"| domain
    infra -.->|"implementerer<br/>queries"| facade
    infra -.->|"implementerer<br/>IRepositories"| usecases
    infra -->|"mapper<br/>aggregates"| domain
    infra -->|"EF Core"| db

    classDef external fill:#999999,stroke:#6B6B6B,color:#fff
    classDef component fill:#85BBF0,stroke:#5D82A8,color:#000
    classDef infraComp fill:#438DCA,stroke:#2F6493,color:#fff
    class blazor,db external
    class facade,usecases,domain component
    class infra infraComp
```

#### Lagenes ansvar — kort opsummering

| Lag | Ansvar | Må afhænge af |
|---|---|---|
| **Domain** | Forretningsregler. Aggregates, Value Objects, domæne-exceptions. | Ingenting. |
| **Facade** | Porte (interfaces) + DTO'er som ydre verden bruger. | Domain. |
| **UseCases** | Orkestrering af et forretningsflow. Geter aggregat, kalder en metode på det, gemmer. | Domain, Facade. |
| **Infrastructure** | EF Core, repositories, query handlers, DI-registrering. | Domain, Facade, UseCases. |
| **Blazor / Api / Console** | Levering: UI eller HTTP. Tager input, kalder en use case eller query, viser resultatet. | Facade. (Composition root må også kende Infrastructure for DI.) |

> **Bemærk SOLID** — denne lagdeling er ren *Dependency Inversion*. Use case-laget ejer `IConsultationRepository`, og Infrastructure implementerer det. Domænet bestemmer kontrakten, og databasen retter sig efter domænet — ikke omvendt.

### 1.6 CQS — kommando vs. query

I MyClinic er læs- og skriv-siderne adskilt **både i kontrakt og implementation**:

- **Skriv-siden (Commands)** går igennem `IXxxUseCase` → henter et aggregat via `IXxxRepository` → kalder en metode på aggregatet → gemmer.
- **Læs-siden (Queries)** går igennem `IXxxQueries` → projekterer direkte fra `AppDbContext` til DTO'er.

Læs-siden går altså **uden om aggregaterne**. Det er bevidst: queries skal være billige, kunne joine på tværs og returnere præcis de felter UI'et har brug for. At tvinge en query til at gå gennem et aggregat ville være pseudo-renlighed.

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

    UI -- "Kommando: Create/Complete/Cancel" --> UC
    UC --> AR
    UC --> Repo
    Repo --> DB

    UI -- "Query: GetAll/Get" --> Q
    Q --> QH
    QH --> DB
```

### 1.7 DDD — Aggregate Root i praksis

`Consultation` er en **Aggregate Root**. Det betyder ifølge `AggregateRoot.cs` fire ting:

1. **Egen livscyklus** — oprettes og afsluttes uafhængigt.
2. **Transaktionsgrænse** — status, note og time ændres som én enhed (`SaveChanges()`).
3. **Eget repository** — `IConsultationRepository`.
4. **Refereres via ID** — andre aggregater holder kun en `Guid`, ikke en objektreference.

Konkret betyder regel #4 at `Consultation` har `PatientId`, `PractitionerId`, `TreatmentTypeId` — **ikke** `Patient Patient { get; }`. Det forhindrer programmøren i at navigere på tværs af aggregat-grænser og dermed lække invarianter.

Aggregate Root'ens vigtigste vagthund er **factory-metoden + privat constructor**:

```csharp
private Consultation(...)         // ingen kan kalde new Consultation(...)
public static Consultation Create(...)  // alle skal igennem her
{
    var k = new Consultation(...);
    k.ValiderIngenOverlap(...);   // overlap-reglen kan ikke omgås
    return k;
}
```

Uanset hvilken use case, frontend, eller test der opretter en consultation, kommer overlap-tjekket altid med — fordi det er det eneste sted koden kan oprettes.

`TimeSlot` er til sammenligning et **Value Object**: ingen identitet, immutable (`record`), sammenlignes på value.

---

## 2. Flow gennem systemet

I dette afsnit følger vi datastrømmen fra Blazor-siden ned gennem lagene. Vi gennemgår fire flows:

1. **Læs-flow** — vis listen af consultations (query).
2. **Skriv-flow** — create en ny consultation (kommando med aggregat-validering).
3. **Skriv-flow** — afslut en consultation (kommando der muterer eksisterende aggregat).
4. **Skriv-flow** — cancel en consultation.

### 2.1 Læs-flow: Show alle consultations

Brugeren navigerer til `/consultations`. Pagen `Consultations.razor` injicerer `IConsultationQueries` og kalder `GetAllAsync()` i `OnInitializedAsync`. Resultatet er en `IReadOnlyList<ConsultationDto>` der bindes direkte ind i `ConsultationTable`-komponenten.

Bemærk at vi **ikke** rammer hverken use case-laget eller domænet på læs-siden — det er CQS i praksis.

```mermaid
sequenceDiagram
    autonumber
    actor U as Bruger
    participant P as Consultations.razor
    participant T as ConsultationTable.razor
    participant Q as IConsultationQueries
    participant QH as ConsultationQueriesImpl
    participant DB as AppDbContext (EF Core)

    U->>P: Naviger til /consultations
    activate P
    P->>Q: GetAllAsync()
    activate Q
    Q->>QH: GetAllAsync()
    activate QH
    QH->>DB: SELECT … FROM Consultations<br/>JOIN Patients, Practitioners, TreatmentTypes
    DB-->>QH: rækker
    QH-->>Q: IReadOnlyList<ConsultationDto>
    deactivate QH
    Q-->>P: liste af DTO'er
    deactivate Q
    P->>T: <ConsultationTable Consultations="..." />
    T-->>U: HTML-tabel
    deactivate P
```

Pointer at hæfte sig ved:

- `AsNoTracking()` bruges i query handler — vi læser kun, EF skal ikke bygge change-tracker.
- DTO'en `ConsultationDto` indeholder `PatientName`, `PractitionerName`, `TreatmentTypeName` som flade strings. Det er **ikke** domænemodellen — det er et **read-model** skræddersyet til UI'et.

### 2.2 Skriv-flow: Create consultation

Brugeren udfylder formularen på `/create-consultation`. When `EditForm` validerer OK, kaldes `CreateConsultationUseCase.Execute(...)` med en `CreateConsultationRequest`. Use case'et **henter referencerede aggregater** for at validere at de eksisterer, henter eksisterende bookinger for både patient og practitioner, og kalder `Consultation.Create(...)` — det er her overlap-tjekket sker. Først derefter persisteres det nye aggregat.

```mermaid
sequenceDiagram
    autonumber
    actor U as Bruger
    participant P as CreateConsultation.razor
    participant UC as CreateConsultationUseCase
    participant BTR as ITreatmentTypeRepository
    participant PR as IPatientRepository
    participant BR as IPractitionerRepository
    participant KR as IConsultationRepository
    participant K as Consultation (Aggregate Root)
    participant DB as AppDbContext

    U->>P: Udfyld form og tryk "Create"
    activate P
    P->>P: EditForm.OnValidSubmit
    P->>UC: Execute(CreateConsultationRequest)
    activate UC

    Note over UC: 1. Materialiser referencer
    UC->>BTR: GetAsync(TreatmentTypeId)
    BTR-->>UC: TreatmentType
    UC->>PR: GetAsync(PatientId)
    PR-->>UC: Patient
    UC->>BR: GetAsync(PractitionerId)
    BR-->>UC: Practitioner

    Note over UC: 2. Get eksisterende<br/>bookinger til overlap-tjek
    UC->>KR: GetForPatientAsync(PatientId)
    KR-->>UC: List<Consultation>
    UC->>KR: GetForPractitionerAsync(PractitionerId)
    KR-->>UC: List<Consultation>

    Note over UC,K: 3. Forretningslogik i aggregatet
    UC->>K: Consultation.Create(timeSlot, ids, bookinger)
    activate K
    K->>K: ValiderIngenOverlap(...)
    K-->>UC: Consultation
    deactivate K

    Note over UC,DB: 4. Persistér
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

#### Hvor sker hvad?

| Trin | Lag | Hvorfor netop her? |
|---|---|---|
| Materialiser referencer (1) | UseCase | Eksistens-tjek på fremmede aggregater hører ikke hjemme i `Consultation` — den ved kun om `Guid`'er. |
| Overlap-tjek (3) | Domain | Det er en *forretningsregel*. Den hører hjemme tæt på dataen den beskytter, så ingen kan omgå den. |
| Persistens (4) | Infrastructure (via repository-interface) | Use case'et kender ikke EF Core — det kender `IConsultationRepository`. |

#### Errorbehandling

- `NotFoundException` kastes hvis et refereret aggregat ikke findes (use case-laget).
- `DomainException` kastes ved overlap eller ugyldigt timeSlot (domænelaget).
- Begge fanges i Razor-pagens `try/catch` og vises som `_fejl`-tekst i UI'et.

### 2.3 Skriv-flow: Complete consultation

Et væsentligt mere kortfattet flow, fordi forretningsreglen ("kan ikke afslutte en allerede completed consultation, note skal udfyldes") ligger inde i selve aggregatet på metoden `Complete(note)`.

```mermaid
sequenceDiagram
    autonumber
    actor U as Bruger
    participant P as CompleteConsultation.razor
    participant Q as IConsultationQueries
    participant UC as CompleteConsultationUseCase
    participant KR as IConsultationRepository
    participant K as Consultation
    participant DB as AppDbContext

    Note over P,Q: Sidens load — vis valgmuligheder
    U->>P: Naviger til /complete-consultation
    P->>Q: GetAllAsync()
    Q-->>P: liste af aktive
    P-->>U: Form med dropdown + note

    Note over U,DB: Submit
    U->>P: Select consultation, skriv note, "Complete"
    P->>UC: Execute(CompleteConsultationRequest)
    activate UC
    UC->>KR: GetAsync(id)
    KR->>DB: SELECT … WHERE Id = @id
    DB-->>KR: række
    KR-->>UC: Consultation (tracked af EF)
    UC->>K: Complete(note)
    activate K
    K->>K: Validér note<br/>Sæt Status = Completed
    deactivate K
    UC->>KR: SaveAsync()
    KR->>DB: SaveChangesAsync()
    DB-->>KR: ok
    UC-->>P: ok
    deactivate UC
    P-->>U: "Consultation completed."
```

> **Bemærk:** Repository'et har **ingen** `Update`-metode. Den er ikke nødvendig — EF Core's change tracker registrerer automatisk at `Status` og `Note` er ændret på en entity der blev hentet via `GetAsync`. `SaveChangesAsync` sender det rette `UPDATE` afsted. Denne detalje er værd at fremhæve for de studerende, fordi det illustrerer at "Unit of Work"-mønsteret er bagt ind i EF — vi skal ikke selv implementere det.

### 2.4 Skriv-flow: Cancel consultation

Næsten identisk med afslut-flowet, blot med færre data:

```mermaid
sequenceDiagram
    autonumber
    actor U as Bruger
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
    DB-->>KR: række
    KR-->>UC: Consultation
    UC->>K: Cancel()
    activate K
    K->>K: Tjek status<br/>Sæt Status = Cancelled
    deactivate K
    UC->>KR: SaveAsync()
    KR->>DB: SaveChangesAsync()
    DB-->>KR: ok
    UC-->>P: ok
    deactivate UC
    P-->>U: "Consultation cancelled."
```

Forskellen til afslut-flowet er at `Cancel()` ikke tager input — den bruger kun aggregatets egen tilstand for at validere at status-overgangen er lovlig (`if (Status == Completed) throw …`).

---

## 3. Sammenhængen til SOLID

To sidst en kort kortlægning af hvordan koden konkret afspejler SOLID-principperne — så de studerende kan genkende dem i kildekoden:

- **S — Single Responsibility:** Hver use case-klasse gør én ting (`CreateConsultationUseCase` opretter; `CompleteConsultationUseCase` afslutter). Repositories laver kun datadgang. Aggregatet beskytter kun sine invarianter.
- **O — Open/Closed:** Vi kan tilføje en ny use case (fx `OmbookConsultationUseCase`) uden at ændre eksisterende kode. Vi kan tilføje en ny frontend uden at røre Domain eller UseCases.
- **L — Liskov Substitution:** Alle implementationer af `IConsultationRepository` skal opføre sig identisk fra use case'ets synspunkt. EF-versionen og en evt. fremtidig in-memory test-double er ombyttelige.
- **I — Interface Segregation:** Læs- og skrive-porte er adskilt (`IConsultationQueries` vs. `IConsultationRepository`). Hver use case har sit eget smalle interface (`ICreateConsultationUseCase`).
- **D — Dependency Inversion:** UseCases-laget definerer `IConsultationRepository`; Infrastructure implementerer det. Det er **omvendt** af hvad man instinktivt vil gøre, og det er præcis hvad der gør domænet uafhængigt af databasen.

---

## 4. Forslag til øvelser

For at teste de studerendes forståelse — opgaver i stigende sværhedsgrad:

1. **Forklar pilen** — peg på pilen i C4-komponentdiagrammet fra `MyClinic.Infrastructure` til `MyClinic.UseCases`. Hvorfor peger den i denne retning, og ikke modsat?
2. **Add en ny invariant** — implementér reglen "*en consultation må højst vare 2 timer*". Hvor i koden placerer du reglen, og hvorfor?
3. **Spor fejlen** — kald `Consultation.Create` med `To = From`. Hvor i kaldekæden kastes exception'en? Hvorfor er det netop dér?
4. **Add en ny use case** — `OmbookConsultationUseCase` der ændrer time på en eksisterende consultation. Hvilke filer skal ændres? Skitsér flowet som sekvensdiagram.
5. **Diskutér CQS-grænsen** — hvorfor må en query lave joins direkte mod `Patient`-tabellen, mens et use case ikke må navigere fra `Consultation` til `Patient`?
