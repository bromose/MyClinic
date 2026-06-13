using Microsoft.EntityFrameworkCore;
using MyClinic.Domain.Enums;
using MyClinic.Domain.Discount;
using MyClinic.Domain.ValueObjects;
using MyClinic.UseCases.Dtos;
using MyClinic.UseCases.Readers;
using MyClinic.Infrastructure.Persistence;

namespace MyClinic.Infrastructure.Readers;

/// <summary>
/// Sequential reference-implementation af Black Friday-simulation.
/// Bruges som baseline for benchmark mod den parallelle version
/// (jf. kap. 23 §23.3.1 + §23.4).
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
        // Step 1: Batch-load alle planned consultations + relaterede aggregater.
        // AsNoTracking — vi muterer ingenting, det er en read-projection.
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

        // Step 2: Sequentialt loop — strategy-kald + DTO-mapping.
        var rapport = new List<DiscountProjectionDto>(consultations.Count);
        foreach (var k in consultations)
        {
            var patient = patients[k.PatientId];
            var bt = treatmentTypes[k.TreatmentTypeId];

            // Genbrug af domain-strategy på query-siden — ren read-projektion.
            // Vi bruger simulatedDate som time så Black Friday-reglen
            // udløses uafhængigt af the consultation's faktiske time.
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
            TotalDiscount: rapport.Sum(r => r.DiscountAmount));
    }
}
