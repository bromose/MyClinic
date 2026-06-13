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

// Bevidst placeret i Microsoft-namespace så composition root får extension metoden
// ind uden at skulle tilføje et ekstra using.
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
///     Registrerer alle infrastruktur-implementeringer: DbContext, repositories og readers.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    // Overload 1: Læs connection string from IConfiguration.
    // Hvis ingen connection string er konfigureret, falder vi tilbage to in-memory —
    // det er praktisk for udvikling og integrationstests.
    
    // HUSK: Database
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

        // Hvis der ikke er opsat en database anvendes SQLite in-memory
        // SQLite in-memory kræver en åben forbindelse for at databasen lever på tværs af scopes.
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

    // Overload 2: Kalderen bestemmer selv hvordan DbContext'en opsættes.
    // Bruges fx from Console, tests eller andre scenarier uden IConfiguration.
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
        // Repositories (use case-internal: aggregat-CRUD)
        services.AddScoped<IConsultationRepository, ConsultationRepository>();
        services.AddScoped<ITreatmentTypeRepository, TreatmentTypeRepository>();
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IPractitionerRepository, PractitionerRepository>();

        // Readers (klient-vendt: DTO-læsning, jf. kap. 12 §12.3.5 —
        // implementeres direkte i Infrastructure uden om use case-laget)
        services.AddScoped<IConsultationReader, ConsultationReader>();
        services.AddScoped<ITreatmentTypeReader, TreatmentTypeReader>();
        services.AddScoped<IPatientReader, PatientReader>();
        services.AddScoped<IPractitionerReader, PractitionerReader>();

        // Notifications-channels (kap. 1 §1.3.10 + kap. 2 §2.3.3 — flere impl
        // af samme interface; ConsultationNotifier i UseCases injicerer
        // IEnumerable<INotification> og kalder dem alle).
        services.AddSingleton<INotification, EmailNotification>();
        services.AddSingleton<INotification, SmsNotification>();

        // Black Friday-simulation (kap. 23 — read-projection).
        // Vi registrerer den parallelle som default — den sekventielle er
        // kun to benchmark-sammenligning from Console-appen.
        services.AddScoped<BlackFridaySimulationSequentialQueryImpl>();
        services.AddScoped<IBlackFridaySimulationQuery, BlackFridaySimulationQueryImpl>();

        // BlackFridayDiscount skal også kunne injiceres som konkret type,
        // ikke bare som IDiscountStrategy (jf. kap. 23 §23.3.1 — query handlers
        // bruger den specifikke strategy, ikke hele CoPaymentCalculator).
        services.AddScoped<BlackFridayDiscount>();
    }
}