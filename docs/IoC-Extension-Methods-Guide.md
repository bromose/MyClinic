# Guide: Move IoC into the layers with extension methods (.NET 10)

> Audience: first-year computer science students
> Project: `MyClinic`
> Prerequisites: You have a working clean architecture project where all DI setup lives in `Program.cs`.

---

## 1. Why are we doing this?

When `Program.cs` becomes a long list of `AddScoped<...>` calls, we break the **Single Responsibility Principle (SRP)**: the composition root suddenly knows everything about the implementation details of every layer. That causes three problems:

1. **Tight coupling.** `Program.cs` (the API layer) imports types from `Infrastructure.Persistence`, `Infrastructure.Repositories`, `UseCases.Consultations` and so on. Any internal change in a layer ripples all the way up to the composition root.
2. **Reuse is hard.** When we later add `MyClinic.Console`, we have to copy the registrations. That violates DRY.
3. **Test setup gets messy.** Integration tests also need to set up DI. If the logic only exists in `Program.cs`, we have to duplicate it.

**Solution:** Each layer provides its *own* `IServiceCollection` extension method. The composition root then writes just three lines:

```csharp
builder.Services.AddDomain();
builder.Services.AddUseCases();
builder.Services.AddInfrastructure(builder.Configuration);
```

That is **SOLID** and **clean architecture** in practice: each layer owns its own dependency setup.

---

## 2. Starting point (what we begin with)

Today `src/MyClinic.Api/Program.cs` looks like this (excerpt):

```csharp
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("MyClinicDb"));

// Repositories
builder.Services.AddScoped<IConsultationRepository, ConsultationRepository>();
builder.Services.AddScoped<ITreatmentTypeRepository, TreatmentTypeRepository>();
builder.Services.AddScoped<IPatientRepository, PatientRepository>();
builder.Services.AddScoped<IPractitionerRepository, PractitionerRepository>();

// Use Cases
builder.Services.AddScoped<ICreateConsultationUseCase, CreateConsultationUseCase>();
builder.Services.AddScoped<ICompleteConsultationUseCase, CompleteConsultationUseCase>();
builder.Services.AddScoped<ICancelConsultationUseCase, CancelConsultationUseCase>();

// Queries
builder.Services.AddScoped<IConsultationQueries, ConsultationQueriesImpl>();
builder.Services.AddScoped<ITreatmentTypeQueries, TreatmentTypeQueriesImpl>();
builder.Services.AddScoped<IPatientQueries, PatientQueriesImpl>();
builder.Services.AddScoped<IPractitionerQueries, PractitionerQueriesImpl>();
```

Notice that `Program.cs` knows at least 11 concrete types from Infrastructure and UseCases. That is what we are going to change.

---

## 3. The pattern: an `IServiceCollection` extension per layer

In .NET 10 the idiomatic way to register DI is still extension methods on `IServiceCollection`. The pattern is:

```csharp
namespace Microsoft.Extensions.DependencyInjection; // <-- deliberate choice

public static class <LayerName>ServiceCollectionExtensions
{
    public static IServiceCollection Add<LayerName>(
        this IServiceCollection services,
        IConfiguration configuration)   // only if the layer needs config
    {
        // registrations
        return services; // enables fluent chaining
    }
}
```

### Why do we place the class in the `Microsoft.Extensions.DependencyInjection` namespace?
Because `Program.cs` already has `using Microsoft.Extensions.DependencyInjection;` implicitly (via `ImplicitUsings`). The extension method thus becomes visible **without** `Program.cs` needing an extra `using`. This is the convention Microsoft itself uses (e.g. `AddDbContext`, `AddControllers`).

### New .NET 10 features we use
- **File-scoped namespaces** (`namespace X;`) — less indentation.
- **Primary constructors** — not relevant here, but worth mentioning in teaching.
- **`TimeProvider`** can be registered here if use cases need access to time (e.g. `services.AddSingleton(TimeProvider.System);`).
- **Keyed services** (`AddKeyedScoped`) — use them if you have multiple implementations of the same interface.

---

## 4. Step 1: the Infrastructure layer

Create a new file: `src/MyClinic.Infrastructure/DependencyInjection.cs`.

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MyClinic.Facade.Queries;
using MyClinic.Infrastructure.Persistence;
using MyClinic.Infrastructure.QueryHandlers;
using MyClinic.Infrastructure.Repositories;
using MyClinic.UseCases; // IRepositories

namespace Microsoft.Extensions.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Database
        var connectionString = configuration.GetConnectionString("MyClinicDb");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            // Development/tests — in-memory
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase("MyClinicDb"));
        }
        else
        {
            // Production — SQL Server
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(connectionString));
        }

        // Repositories (Use Case interfaces → Infrastructure implementations)
        services.AddScoped<IConsultationRepository, ConsultationRepository>();
        services.AddScoped<ITreatmentTypeRepository, TreatmentTypeRepository>();
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IPractitionerRepository, PractitionerRepository>();

        // Queries (Facade interfaces → Infrastructure implementations)
        services.AddScoped<IConsultationQueries, ConsultationQueriesImpl>();
        services.AddScoped<ITreatmentTypeQueries, TreatmentTypeQueriesImpl>();
        services.AddScoped<IPatientQueries, PatientQueriesImpl>();
        services.AddScoped<IPractitionerQueries, PractitionerQueriesImpl>();

        return services;
    }
}
```

### Points for the students
- **The Infrastructure layer knows Infrastructure types.** That is fine. The composition root should not.
- **Configuration lives with the layer that needs it.** The connection string is read here, not in `Program.cs`.
- **`return services;`** gives us *fluent syntax*: `services.AddInfrastructure(cfg).AddUseCases();`

---

## 5. Step 2: the UseCases layer

Create a new file: `src/MyClinic.UseCases/DependencyInjection.cs`.

```csharp
using MyClinic.Facade.UseCases;
using MyClinic.UseCases.Consultations;

namespace Microsoft.Extensions.DependencyInjection;

public static class UseCasesServiceCollectionExtensions
{
    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        services.AddScoped<ICreateConsultationUseCase, CreateConsultationUseCase>();
        services.AddScoped<ICompleteConsultationUseCase, CompleteConsultationUseCase>();
        services.AddScoped<ICancelConsultationUseCase, CancelConsultationUseCase>();

        return services;
    }
}
```

If you later add a `TimeProvider` or a logger abstraction at the use case level, this is where it should be registered — not in `Program.cs`.

---

## 6. Step 3: the Domain layer (optional, but good to show)

The Domain layer has *no* dependencies by default — that is the whole point of DDD. But sometimes you will register **domain services** (e.g. an `IPriceCalculator` or an `IConsultationPolicy`).

Create — if it becomes relevant — `src/MyClinic.Domain/DependencyInjection.cs`:

```csharp
namespace Microsoft.Extensions.DependencyInjection;

public static class DomainServiceCollectionExtensions
{
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        // services.AddSingleton<IPriceCalculator, PriceCalculator>();
        return services;
    }
}
```

If the domain has nothing to register right now — then *don't create the file*. Empty ceremony is worse than no ceremony.

---

## 7. Step 4: clean up `Program.cs`

After the refactoring, `src/MyClinic.Api/Program.cs` looks like this:

```csharp
using MyClinic.Infrastructure;
using MyClinic.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Infrastructure (web/API-specific)
builder.Services.AddOpenApi();
builder.Services.AddControllers();

// Application layers — each extension method owns its own setup
builder.Services
    .AddUseCases()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Seed test data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    new SeedData().Initialize(db);
}

app.MapOpenApi();
app.MapScalarApiReference();
app.MapControllers();

app.Run();
```

Compare with before: we have gone from **~20 lines of DI setup spread across all layers** to **three lines** that express intent ("I want use cases and infrastructure"). Readability and maintainability are markedly better.

### Important usings that disappear
You can remove these `using` statements from `Program.cs` — they no longer belong in the composition root:
- `Microsoft.EntityFrameworkCore`
- `MyClinic.Facade.Queries`
- `MyClinic.Facade.UseCases`
- `MyClinic.Infrastructure.QueryHandlers`
- `MyClinic.Infrastructure.Repositories`
- `MyClinic.UseCases`
- `MyClinic.UseCases.Consultations`

Only `MyClinic.Infrastructure.Persistence` is kept, because `SeedData` is still called directly in the composition root.

---

## 8. Bonus: the equivalent refactoring of `MyClinic.Console`

Now the console project can reuse the same setup:

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services
    .AddUseCases()
    .AddInfrastructure(builder.Configuration);

var host = builder.Build();
// ... use host.Services.GetRequiredService<ICreateConsultationUseCase>() etc.
```

**This is the big win of the refactoring:** There is exactly one place where each layer's DI is described. If we add a new repository implementation, there is exactly one place to update.

---

## 9. Checklist for the students

Go through these items after you have done the refactoring:

- [ ] There is exactly one `DependencyInjection.cs` (or `<Layer>ServiceCollectionExtensions.cs`) per layer that has something to register.
- [ ] All extension methods live in the `Microsoft.Extensions.DependencyInjection` namespace.
- [ ] All methods return `IServiceCollection` so they can be chained.
- [ ] `Program.cs` contains no `AddScoped<ISomething, SomethingImpl>()` calls for domain/application types.
- [ ] `Program.cs` has no `using` statements for `Repositories`, `QueryHandlers` or `Consultations` namespaces.
- [ ] The Infrastructure layer reads connection strings from `IConfiguration` itself.
- [ ] The solution builds without warnings: `dotnet build`.
- [ ] The API starts and the Scalar UI works at `/scalar/v1`.

---

## 10. Discussion questions (for class discussion)

1. Why did we choose the namespace `Microsoft.Extensions.DependencyInjection` rather than, say, `MyClinic.Infrastructure`?
2. What is the advantage of returning `IServiceCollection` from extension methods? What do we lose if we return `void`?
3. Where would you place the registration of `IHttpClientFactory`? Argue from clean architecture.
4. Could we have used *assembly scanning* (e.g. Scrutor) instead of listing every `AddScoped` manually? What is the trade-off for first-year code?
5. Why did we use `AddScoped` and not `AddSingleton` for repositories? (Hint: `DbContext`.)

---

## 11. Puzzles and pitfalls

**Pitfall 1 — Circular project references.**
`Infrastructure` references `UseCases` (for the interface `IConsultationRepository`). That is OK. But `UseCases` must **never** reference `Infrastructure` — that would break the dependency rule of clean architecture. Check the `.csproj` files.

**Pitfall 2 — Double registration.**
If you accidentally call `AddUseCases()` in two different files, the same registration runs twice. `AddScoped` allows it (last one wins), but it is a sign that the composition root is unclear. Stick to one place.

**Pitfall 3 — Configuration in the wrong layer.**
It is tempting to pass `IConfiguration` down through all layers. Don't. Only the composition root and Infrastructure should know about `IConfiguration`. UseCases/Domain should take *strongly typed* options (`IOptions<T>`) or simple values as parameters.

---

## 12. Summary

| Before | After |
|---|---|
| ~20 lines of DI in `Program.cs` | 3 lines in `Program.cs` |
| The API layer knows Infrastructure types | The API layer only knows the extension method |
| Configuration spread out | Configuration lives with the layer that uses it |
| Hard to reuse in Console/tests | Direct reuse: the same `AddInfrastructure` everywhere |

This is **SOLID in practice**: each layer has one responsibility — including for its own DI setup.
