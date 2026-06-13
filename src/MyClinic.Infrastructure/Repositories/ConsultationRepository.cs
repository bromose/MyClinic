using Microsoft.EntityFrameworkCore;
using MyClinic.Domain.Entities;
using MyClinic.Infrastructure.Persistence;
using MyClinic.UseCases;

namespace MyClinic.Infrastructure.Repositories;

public class ConsultationRepository : IConsultationRepository
{
    private readonly AppDbContext _db;

    public ConsultationRepository(AppDbContext db) => _db = db;

    public async Task<Consultation?> GetAsync(Guid id)
        => await _db.Consultations.FirstOrDefaultAsync(k => k.Id == id);

    public async Task<IReadOnlyList<Consultation>> GetForPatientAsync(Guid patientId)
        => await _db.Consultations.Where(k => k.PatientId == patientId).ToListAsync();

    public async Task<IReadOnlyList<Consultation>> GetForPractitionerAsync(Guid practitionerId)
        => await _db.Consultations.Where(k => k.PractitionerId == practitionerId).ToListAsync();

    public async Task AddAsync(Consultation consultation)
        => await _db.Consultations.AddAsync(consultation);

    // BEMÆRK: Ingen Update()-kald!
    // EF tracker automatisk ændringer på entities der er loaded via GetAsync.
    public async Task SaveAsync()
        => await _db.SaveChangesAsync();
}
