using Microsoft.EntityFrameworkCore;
using MyClinic.Domain.Entities;
using MyClinic.Infrastructure.Persistence;
using MyClinic.UseCases;

namespace MyClinic.Infrastructure.Repositories;

public class TreatmentTypeRepository : ITreatmentTypeRepository
{
    private readonly AppDbContext _db;
    public TreatmentTypeRepository(AppDbContext db) => _db = db;

    public async Task<TreatmentType?> GetAsync(Guid id)
        => await _db.TreatmentTypes.FindAsync(id);
}

public class PatientRepository : IPatientRepository
{
    private readonly AppDbContext _db;
    public PatientRepository(AppDbContext db) => _db = db;

    public async Task<Patient?> GetAsync(Guid id)
        => await _db.Patients.FindAsync(id);
}

public class PractitionerRepository : IPractitionerRepository
{
    private readonly AppDbContext _db;
    public PractitionerRepository(AppDbContext db) => _db = db;

    public async Task<Practitioner?> GetAsync(Guid id)
        => await _db.Practitioners.FindAsync(id);
}
