using Microsoft.EntityFrameworkCore;
using MyClinic.Domain.Enums;
using MyClinic.Domain.Discount;
using MyClinic.Domain.ValueObjects;
using MyClinic.UseCases.Dtos;
using MyClinic.UseCases.Readers;
using MyClinic.Infrastructure.Persistence;

namespace MyClinic.Infrastructure.Readers;

/// <summary>
/// Sequential reference implementation of the Black Friday simulation.
/// Used as a baseline for benchmarking against the parallel version
/// (cf. chapter 23 §23.3.1 + §23.4).
/// </summary>
public sealed class BlackFridaySimulationSequentialQueryImpl : IBlackFridaySimulationQuery
{
    private readonly AppDbContext _db;
    private readonly BlackFridayDiscount _blackFridayDiscount;

    public BlackFridaySimulationSequentialQueryImpl(
        AppDbContext db,
        BlackFridayDiscount blackFridayDiscount)
    {
        _db = db;
        _blackFridayDiscount = blackFridayDiscount;
    }

    public async Task<BlackFridayReportDto> Execute(DateTime simulatedDate)
    {
        // Step 1: Batch load all planned consultations + related aggregates.
        // AsNoTracking — nothing is mutated, this is a read projection.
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

        // Step 2: Sequential loop — strategy call + DTO mapping.
        var rapport = new List<DiscountProjectionDto>(consultations.Count);
        foreach (var k in consultations)
        {
            var patient = patients[k.PatientId];
            var bt = treatmentTypes[k.TreatmentTypeId];

            // Reuse of the domain strategy on the query side — a pure read projection.
            // simulatedDate is used as the time so the Black Friday rule
            // triggers independently of the consultation's actual time.
            var time = new TimeSlot(simulatedDate, simulatedDate.AddMinutes(15));
            var discount = _blackFridayDiscount.Calculate(time, bt, patient);

            rapport.Add(new DiscountProjectionDto(
                ConsultationId: k.Id,
                CoPaymentAmount: bt.CoPaymentAmount.Amount,
                DiscountAmount: discount.Amount));
        }

        return new BlackFridayReportDto(
            NumberOfBookings: rapport.Count,
            NumberWithDiscount: rapport.Count(r => r.DiscountAmount > 0),
            TotalDiscount: rapport.Sum(r => r.DiscountAmoun