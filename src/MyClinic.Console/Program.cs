using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyClinic.Domain.Entities;
using MyClinic.Domain.Enums;
using MyClinic.Domain.Discount;
using MyClinic.Domain.ValueObjects;
using MyClinic.UseCases.Dtos;
using MyClinic.UseCases.Consultations;
using MyClinic.UseCases.Readers;
using MyClinic.Infrastructure;
using MyClinic.Infrastructure.Persistence;
using MyClinic.Infrastructure.Readers;

const string ConnectionString =
    @"Server=localhost;Database=MyClinicDb;Trusted_Connection=True;TrustServerCertificate=True;";

var services = new ServiceCollection();

// Application layers — exactly the same extension methods as the Api uses.
// Console chooses its own DbContext setup (SQL Server LocalDB here).
services
    .AddUseCases()
    .AddInfrastructure(options => options.UseSqlServer(ConnectionString));

var serviceProvider = services.BuildServiceProvider();

// Seed test data
using (var scope = serviceProvider.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    new SeedData().Initialize(db);
}

await RunMenuAsync(serviceProvider);

static async Task RunMenuAsync(IServiceProvider rootSp)
{
    while (true)
    {
        Console.WriteLine();
        Console.WriteLine("=== MyClinic ===");
        Console.WriteLine("1. Show master data");
        Console.WriteLine("2. Show consultations");
        Console.WriteLine("3. Create consultation");
        Console.WriteLine("4. Complete consultation");
        Console.WriteLine("5. Cancel consultation");
        Console.WriteLine("6. Seed many consultations (for benchmarking)");
        Console.WriteLine("7. Benchmark Black Friday discount (sequential vs. parallel)");
        Console.WriteLine("0. Exit");
        Console.Write("Choice: ");

        var input = Console.ReadLine()?.Trim();
        if (input == "0")
            break;

        using var scope = rootSp.CreateScope();
        var sp = scope.ServiceProvider;

        try
        {
            switch (input)
            {
                case "1":
                    await ShowMasterDataAsync(sp);
                    break;
                case "2":
                    await VisConsultationsAsync(sp);
                    break;
                case "3":
                    await CreateConsultationAsync(sp);
                    break;
                case "4":
                    await CompleteConsultationAsync(sp);
                    break;
                case "5":
                    await CancelConsultationAsync(sp);
                    break;
                case "6":
                    await SeedManyConsultationsAsync(sp);
                    break;
                case "7":
                    await BenchmarkBlackFridayAsync(sp);
                    break;
                default:
                    Console.WriteLine("Invalid choice.");
                    break;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }
}

static async Task ShowMasterDataAsync(IServiceProvider sp)
{
    var treatmentTypes = sp.GetRequiredService<ITreatmentTypeReader>();
    var patients = sp.GetRequiredService<IPatientReader>();
    var practitioners = sp.GetRequiredService<IPractitionerReader>();

    Console.WriteLine("\n--- TreatmentTypes ---");
    foreach (var b in await treatmentTypes.GetAllAsync())
        Console.WriteLine($"  {b.Id}: {b.Name}");

    Console.WriteLine("\n--- Patients ---");
    foreach (var p in await patients.GetAllAsync())
        Console.WriteLine($"  {p.Id}: {p.Name}");

    Console.WriteLine("\n--- Practitioners ---");
    foreach (var b in await practitioners.GetAllAsync())
        Console.WriteLine($"  {b.Id}: {b.Name} ({b.Specialty})");
}

static async Task VisConsultationsAsync(IServiceProvider sp)
{
    var queries = sp.GetRequiredService<IConsultationReader>();
    var liste = await queries.GetAllAsync();

    Console.WriteLine("\n--- Consultations ---");
    if (liste.Count == 0)
    {
        Console.WriteLine("  (none)");
        return;
    }

    foreach (var k in liste)
    {
        Console.WriteLine($"  {k.Id}");
        Console.WriteLine($"    {k.From:yyyy-MM-dd HH:mm} - {k.To:HH:mm} | {k.PatientName} | {k.PractitionerName} | {k.TreatmentTypeName} | {k.Status}");
    }
}

static async Task CreateConsultationAsync(IServiceProvider sp)
{
    var treatmentTypes = sp.GetRequiredService<ITreatmentTypeReader>();
    var patients = sp.GetRequiredService<IPatientReader>();
    var practitioners = sp.GetRequiredService<IPractitionerReader>();
    var useCase = sp.GetRequiredService<ICreateConsultationUseCase>();

    var typer = (await treatmentTypes.GetAllAsync()).ToList();
    var patientsList = (await patients.GetAllAsync()).ToList();
    var practitionersList = (await practitioners.GetAllAsync()).ToList();

    if (typer.Count == 0 || patientsList.Count == 0 || practitionersList.Count == 0)
    {
        Console.WriteLine("Missing master data. Ensure at least one treatment type, patient, and practitioner exist.");
        return;
    }

    Console.Write("From (yyyy-MM-dd HH:mm): ");
    if (!DateTime.TryParse(Console.ReadLine(), out var from))
    {
        Console.WriteLine("Invalid date.");
        return;
    }

    Console.Write("To (yyyy-MM-dd HH:mm): ");
    if (!DateTime.TryParse(Console.ReadLine(), out var to))
    {
        Console.WriteLine("Invalid date.");
        return;
    }

    var typeId = SelectGuid(typer.Select(t => (t.Id, t.Name)), "TreatmentType");
    var patientId = SelectGuid(patientsList.Select(p => (p.Id, p.Name)), "Patient");
    var practitionerId = SelectGuid(practitionersList.Select(b => (b.Id, $"{b.Name} ({b.Specialty})")), "Practitioner");

    if (typeId is null || patientId is null || practitionerId is null)
        return;

    await useCase.Execute(new CreateConsultationRequest(from, to, typeId.Value, patientId.Value, practitionerId.Value));
    Console.WriteLine("Consultation created.");
}

static async Task CompleteConsultationAsync(IServiceProvider sp)
{
    var queries = sp.GetRequiredService<IConsultationReader>();
    var useCase = sp.GetRequiredService<ICompleteConsultationUseCase>();

    var liste = await queries.GetAllAsync();
    var aktive = liste.Where(k => k.Status != "Cancelled").ToList();

    if (aktive.Count == 0)
    {
        Console.WriteLine("No active consultations.");
        return;
    }

    var consultationId = SelectConsultationGuid(aktive);
    if (consultationId is null)
        return;

    Console.Write("Note: ");
    var note = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(note))
    {
        Console.WriteLine("Note is required.");
        return;
    }

    await useCase.Execute(new CompleteConsultationRequest(consultationId.Value, note));
    Console.WriteLine("Consultation completed.");
}

static async Task CancelConsultationAsync(IServiceProvider sp)
{
    var queries = sp.GetRequiredService<IConsultationReader>();
    var useCase = sp.GetRequiredService<ICancelConsultationUseCase>();

    var liste = await queries.GetAllAsync();
    var aktive = liste.Where(k => k.Status != "Cancelled").ToList();

    if (aktive.Count == 0)
    {
        Console.WriteLine("No active consultations.");
        return;
    }

    var consultationId = SelectConsultationGuid(aktive);
    if (consultationId is null)
        return;

    await useCase.Execute(new CancelConsultationRequest(consultationId.Value));
    Console.WriteLine("Consultation cancelled.");
}

static Guid? SelectGuid<T>(IEnumerable<(Guid Id, T Label)> items, string label)
{
    var liste = items.ToList();
    for (var i = 0; i < liste.Count; i++)
        Console.WriteLine($"  {i + 1}. {liste[i].Label}");

    Console.Write($"Select {label} (no.): ");
    if (!int.TryParse(Console.ReadLine(), out var nr) || nr < 1 || nr > liste.Count)
    {
        Console.WriteLine("Invalid choice.");
        return null;
    }

    return liste[nr - 1].Id;
}

static Guid? SelectConsultationGuid(List<ConsultationDto> liste)
{
    for (var i = 0; i < liste.Count; i++)
    {
        var k = liste[i];
        Console.WriteLine($"  {i + 1}. {k.From:yyyy-MM-dd HH:mm} - {k.PatientName} - {k.PractitionerName} ({k.Status})");
    }

    Console.Write("Select consultation (no.): ");
    if (!int.TryParse(Console.ReadLine(), out var nr) || nr < 1 || nr > liste.Count)
    {
        Console.WriteLine("Invalid choice.");
        return null;
    }

    return liste[nr - 1].Id;
}

// === Seed many consultations (chapter 23 — benchmark data) ===============

static async Task SeedManyConsultationsAsync(IServiceProvider sp)
{
    Console.Write("Number of consultations to create (default 12000): ");
    var input = Console.ReadLine()?.Trim();
    if (!int.TryParse(input, out var count) || count <= 0)
        count = 12000;

    var db = sp.GetRequiredService<AppDbContext>();
    var beregner = sp.GetRequiredService<ICoPaymentCalculator>();

    // Ensure master data exists
    var treatmentTypes = await db.TreatmentTypes.ToListAsync();
    var patients = await db.Patients.ToListAsync();
    var practitioners = await db.Practitioners.ToListAsync();

    if (treatmentTypes.Count == 0 || patients.Count == 0 || practitioners.Count == 0)
    {
        Console.WriteLine("Missing master data. Initialize the DB first.");
        return;
    }

    // Add a treatment type with a co-payment if none exists —
    // otherwise the discounts will always be 0 and the benchmark gets boring.
    var betalingsType = treatmentTypes.FirstOrDefault(bt => bt.RequiresCoPayment);
    if (betalingsType is null)
    {
        betalingsType = new TreatmentType("Preventive examination", new CoPaymentAmount(800));
        db.TreatmentTypes.Add(betalingsType);
        treatmentTypes.Add(betalingsType);
        await db.SaveChangesAsync();
    }

    var sw = Stopwatch.StartNew();
    var rng = new Random(42);
    var basetid = DateTime.UtcNow.AddDays(1).Date.AddHours(8);

    Console.WriteLine($"Creating {count} consultations …");

    var batch = new List<Consultation>(1000);
    for (var i = 0; i < count; i++)
    {
        var bt = treatmentTypes[rng.Next(treatmentTypes.Count)];
        var patient = patients[rng.Next(patients.Count)];
        var practitioner = practitioners[rng.Next(practitioners.Count)];

        // Spread across 365 days with random minutes — overlaps are ignored
        // for the benchmark purpose (Consultation.Create is not called with
        // the overlap list; we seed directly for speed).
        var from = basetid.AddDays(i % 365).AddMinutes(rng.Next(60 * 8));
        var to = from.AddMinutes(15);
        var time = new TimeSlot(from, to);

        var consultation = Consultation.Create(
            time,
            bt,
            patient,
            practitioner.Id,
            existingForPatient: Array.Empty<Consultation>(),
            existingForPractitioner: Array.Empty<Consultation>(),
            coPaymentCalculator: beregner);

        batch.Add(consultation);

        if (batch.Count >= 1000)
        {
            db.Consultations.AddRange(batch);
            await db.SaveChangesAsync();
            batch.Clear();
        }
    }

    if (batch.Count > 0)
    {
        db.Consultations.AddRange(batch);
        await db.SaveChangesAsync();
    }

    sw.Stop();
    var totalNow = await db.Consultations.CountAsync();
    Console.WriteLine($"Done. Added {count} in {sw.ElapsedMilliseconds:N0} ms. Total in DB: {totalNow:N0}.");
}

// === Benchmark Black Friday discount (chapter 23 §23.4) ======================

static async Task BenchmarkBlackFridayAsync(IServiceProvider sp)
{
    var simulatedDate = NextBlackFriday();
    Console.WriteLine($"Simulating Black Friday {simulatedDate:yyyy-MM-dd} …");

    // Sequential reference (registered as a concrete type so both can be resolved)
    var sekventiel = sp.GetRequiredService<BlackFridaySimulationSequentialQueryImpl>();
    var parallel = sp.GetRequiredService<IBlackFridaySimulationQuery>();

    // Warm-up so JIT and EF Core don't pollute the first measurement.
    _ = await sekventiel.Execute(simulatedDate);

    var sw = Stopwatch.StartNew();
    var sequentialResult = await sekventiel.Execute(simulatedDate);
    sw.Stop();
    Console.WriteLine($"Sequential: {sw.ElapsedMilliseconds:N0} ms");

    sw.Restart();
    var parallelResultat = await parallel.Execute(simulatedDate);
    sw.Stop();
    Console.WriteLine($"Parallel:    {sw.ElapsedMilliseconds:N0} ms");

    Console.WriteLine();
    Console.WriteLine($"Bookings:    {parallelResultat.NumberOfBookings:N0}");
    Console.WriteLine($"With discount:   {parallelResultat.NumberWithDiscount:N0}");
    Console.WriteLine($"Total discount:  {parallelResultat.TotalDiscount:N0} kr.");

    if (sequentialResult.TotalDiscount != parallelResultat.TotalDiscount
        || sequentialResult.NumberOfBookings != parallelResultat.NumberOfBookings
        || sequentialResult.NumberWithDiscount != parallelResultat.NumberWithDiscount)
    {
        Console.WriteLine();
        Console.WriteLine("⚠ INCONSISTENCY: parallel and sequential returned different results!");
    }
}

static DateTime NextBlackFriday()
{
    var today = DateTime.Today;
    var year = today.Year;
    var bf = BlackFridayThisYear(year);
    if (bf < today) bf = BlackFridayThisYear(year + 1);
    return bf;
}

static DateTime BlackFridayThisYear(int year)
{
    var nov1 = new DateTime(year, 11, 1);
    var daysToFirstFriday = ((int)DayOfWeek.Friday - (int)nov1.DayOfWeek + 7) % 7;
    return nov1.AddDays(daysToFirstFriday + 21);   // 4th Friday of Nov