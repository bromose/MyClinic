using Microsoft.EntityFrameworkCore;
using MyClinic.UseCases.Dtos;
using MyClinic.UseCases.Readers;
using MyClinic.Infrastructure.Persistence;

namespace MyClinic.Infrastructure.Readers;

internal sealed class ConsultationReader : IConsultationReader
{
    private readonly AppDbContext _db;

    public ConsultationReader(AppDbContext db) => _db = db;

    public async Task<ConsultationDto?> GetAsync(Guid id)
    {
        // Ingen Include — vi har kun Guid-referencer, ingen navigation properties.
        // Name-felter hentes via separate lookups eller joins.
        return await _db.Consultations
            .AsNoTracking()
            .Where(k => k.Id == id)
            .Select(k => new ConsultationDto(
                k.Id,
                k.Time.From,
                k.Time.To,
                k.TreatmentTypeId,
                _db.TreatmentTypes.Where(bt => bt.Id == k.TreatmentTypeId).Select(bt => bt.Name).FirstOrDefault() ?? "",
                k.PatientId,
                _db.Patients.Where(p => p.Id == k.PatientId).Select(p => p.Name).FirstOrDefault() ?? "",
                k.PractitionerId,
                _db.Practitioners.Where(b => b.Id == k.PractitionerId).Select(b => b.Name).FirstOrDefault() ?? "",
                k.Status.ToString(),
                k.Note))
            .FirstOrDefaultAsync();
    }

    public async Task<IReadOnlyList<ConsultationDto>> GetAllAsync()
    {
        return await GetAllQueryable().ToListAsync();
    }

    public async Task<IReadOnlyList<ConsultationDto>> GetForMonthAsync(int year, int month)
    {
        return await GetAllQueryable().Where(a => a.From.Year == year && a.From.Month == month).ToListAsync();
    }

    private IQueryable<ConsultationDto> GetAllQueryable()
    {
        return _db.Consultations
            .AsNoTracking()
            .Select(k => new ConsultationDto(
                k.Id,
                k.Time.From,
                k.Time.To,
                k.TreatmentTypeId,
                _db.TreatmentTypes.Where(bt => bt.Id == k.TreatmentTypeId).Select(bt => bt.Name).FirstOrDefault() ??
                "",
                k.PatientId,
                _db.Patients.Where(p => p.Id == k.PatientId).Select(p => p.Name).FirstOrDefault() ?? "",
                k.PractitionerId,
                _db.Practitioners.Where(b => b.Id == k.PractitionerId).Select(b => b.Name).FirstOrDefault() ?? "",
                k.Status.ToString(),
                k.Note)).AsQueryable();
    }
}

internal sealed class TreatmentTypeReader : ITreatmentTypeReader
{
    private readonly AppDbContext _db;
    public TreatmentTypeReader(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<TreatmentTypeDto>> GetAllAsync()
        => await _db.TreatmentTypes.AsNoTracking()
            .Select(b => new TreatmentTypeDto(b.Id, b.Name))
            .ToListAsync();
}

internal sealed class PatientReader : IPatientReader
{
    private readonly AppDbContext _db;
    public PatientReader(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<PatientDto>> GetAllAsync()
        => await _db.Patients.AsNoTracking()
            .Select(p => new PatientDto(p.Id, p.Name))
            .ToListAsync();
}

internal sealed class PractitionerReader : IPractitionerReader
{
    private readonly AppDbContext _db;
    public PractitionerReader(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<PractitionerDto>> GetAllAsync()
        => await _db.Practitioners.AsNoTracking()
            .Select(b => new PractitionerDto(b.Id, b.Name, b.Specialty))
            .ToListAsync();
}
