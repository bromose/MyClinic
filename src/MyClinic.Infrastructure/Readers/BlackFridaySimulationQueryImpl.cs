using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using MyClinic.Domain.Enums;
using MyClinic.Domain.Discount;
using MyClinic.Domain.ValueObjects;
using MyClinic.UseCases.Dtos;
using MyClinic.UseCases.Readers;
using MyClinic.Infrastructure.Persistence;

namespace MyClinic.Infrastructure.Readers;

/// <summary>
/// Parallel implementation of the Black Friday simulation.
/// Uses Parallel.ForEachAsync + ConcurrentBag to distribute
/// the strategy calculation across CPU cores (cf. chapter 23 §23.3.3).
/// The strategy is stateless and therefore thread-safe (cf. chapter 23 §23.3.5).
/// </summary>
internal sealed class BlackFridaySimulationQueryImpl : IBlackFridaySimulationQuery
{
    private readonly AppDbContext _db;
    private readonly BlackFridayDiscount _blackFridayDiscount;

    public BlackFridaySimulationQueryImpl(
        AppDbContext db,
        BlackFridayDiscount blackFridayDiscount)
    {
        _db = db;
        _blackFridayDiscount = blackFridayDiscount;
    }

    public async Task<BlackFridayReportDto> Execute(DateTime simulatedDate)
    {
        // Step 1: Batch load (same as the sequential version — avoid N+1, cf. §23.3.2).
        var consultations = await _db.Consultations
            .AsNoTracking()
            .Where(k => k.Status == ConsultationStatus.Planned)
            .ToListAsync();

        var patientIds = consultations.Select(k => k.PatientId).Distinct().ToList();
        var patients = await _db.Patients
            .AsNoTracking()
            .Where(p => patientIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        var treatmentTypeIds = consultations.Select(k => k.TreatmentTypeId).Distinct().ToList();
        var treatmentTypes = await _db.TreatmentTypes
            .AsNoTracking()
            .Where(bt => treatmentTypeIds.Contains(bt.Id))
            .ToDictionaryAsync(bt => bt.Id);

        // Step 2: Parallel calculation. ConcurrentBag allows multiple threads to
        // add concurrently without a lock (cf. §23.3.3).
        var rapport = new ConcurrentBag<DiscountProjectionDto>();

        await Parallel.ForEachAsync(
            consultations,
            new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
            async (k, ct) =>
            {
                var patient = patients[k.PatientId];
                var bt = treatmentTypes[k.TreatmentTypeId];

                var time = new TimeSlot(simulatedDate, simulatedDate.AddMinutes(15));
                var discount = _blackFridayDiscount.Calculate(time, bt, patient);

                rapport.Add(new DiscountProjectionDto(
                    ConsultationId: k.Id,
                    CoPaymentAmount: bt.CoPaymentAmount.Amount,
                    DiscountAmount: discount.Amount));

                // The body must be async for Parallel.ForEachAsync — but there is
                // no actual async work here (all I/O is already done).
                await Task.CompletedTask;
            });

        return new BlackFridayReportDto(
            NumberOfBookings: rapport.Count,
            NumberWithDiscount: rapport.Count(r => r.DiscountAmount > 0),
            TotalDiscount: rapport.Sum(r => 