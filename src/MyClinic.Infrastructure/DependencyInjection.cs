using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MyClinic.Domain.Notification;
using MyClinic.Domain.Discount;
using MyClinic.Infrastructure.Notification;
using MyClinic.Infrastructure.Persistence;
using MyClinic.Infrastructure.Readers;
using MyClinic.Infrastructure.Repositories;
using MyClinic.UseCases;
using MyClinic.UseCases.Readers;

// Deliberately placed in the Microsoft namespace so the composition root gets the
// extension method without having to add an extra using.
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
///     Registers all infrastructure implementations: DbContext, repositories and readers.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    // Overload 1: Read the connection string from IConfiguration.
    // If no connection string is configured, we fall back to in-memory —
    // which is convenient for development and integration tests.

    // REMEMBER: Database
    // https://github.com/dotnet/SqlClient/issues/2239
    // https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/projects?tabs=dotnet-core-cli
    // Add-Migration InitialMigration -Context AppDbContext -Project MyClinic.Infrastructure
    // Update-Database -Context AppDbContext -Project MyClinic.Infrastructure
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var sqlServerString = configuration.GetConnectionString("SqlServer");
        if (!string.IsNullOrWhiteSpace(sqlServerString))
            return services.AddInfrastructure(options => options.UseSqlServer(sqlServerString));

        var sqliteString = configuration.GetConnectionString("Sqlite");
        if (!string.IsNullOrWhiteSpace(sqliteString))
            return services.AddInfrastructure(options => options.UseSqlite(sqliteString));

        // If no database is configured, SQLite in-memory is used.
        // SQLite in-memory requires an open connection for the database to live across scopes.
        var sqliteConnection = new SqliteConnection("DataSource=:memory:");
        sqliteConnection.Open();
        services.AddSingleton(sqliteConnection);

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            options.UseSqlite(serviceProvider.GetRequiredService<SqliteConnection>());
        });

        RegisterRepositoriesAndReaders(services);
        return services;
    }

    // Overload 2: The caller decides how the DbContext is configured.
    // Used e.g. from Console, tests or other scenarios without IConfiguration.
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureDb)
    {
        services.AddDbContext<AppDbContext>(options =>
        {
            options.LogTo(Console.WriteLine);
            options.EnableSensitiveDataLogging();
            options.EnableDetailedErrors();
            configureDb(options);
        });

        RegisterRepositoriesAndReaders(services);
        return services;
    }

    private static void RegisterRepositoriesAndReaders(IServiceCollection services)
    {
        // Repositories (use case-internal: aggregate CRUD)
        services.AddScoped<IConsultationRepository, ConsultationRepository>();
        services.AddScoped<ITreatmentTypeRepository, TreatmentTypeRepository>();
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IPractitionerRepository, PractitionerRepository>();

        // Readers (client-facing: DTO reads, cf. chapter 12 §12.3.5 —
        // implemented directly in Infrastructure, bypassing the use case layer)
        services.AddScoped<IConsultationReader, ConsultationReader>();
        services.AddScoped<ITreatmentTypeReader, TreatmentTypeReader>();
        services.AddScoped<IPatientReader, PatientReader>();
        services.AddScoped<IPractitionerReader, PractitionerReader>();

        // Notification channels (chapter 1 §1.3.10 + chapter 2 §2.3.3 — multiple
        // implementations of the same interface; ConsultationNotifier in UseCases
        // injects IEnumerable<INotification> and calls them all).
        services.AddSingleton<INotification, EmailNotification>();
        services.AddSingleton<INotification, SmsNotification>();

        // Black Friday simulation (chapter 23 — read projection).
        // The parallel implementation is registered as default — the sequential
        // one is only for benchmark comparison from the Console app.
        services.AddScoped<BlackFridaySimulationSequentialQueryImpl>();
        services.AddScoped<IBlackFridaySimulationQuery, BlackFridaySimulationQueryImpl>();

        // BlackFridayDiscount must also be injectable as a concrete type,
        // not just as IDiscountStrategy (cf. chapter 23 §23.3.1 — query handlers
        // use the specific strategy, not the whole CoPaymentCalculator).
        services.AddS