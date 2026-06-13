using MyClinic.Domain.Entities;

namespace MyClinic.UseCases;

// Repository-interfaces: kontrakt for datadgang to domæneobjekter.
// Placeres i Use Case-laget — implementeres i Infrastructure.

public interface IConsultationRepository
{
    Task<Consultation?> GetAsync(Guid id);
    Task<IReadOnlyList<Consultation>> GetForPatientAsync(Guid patientId);
    Task<IReadOnlyList<Consultation>> GetForPractitionerAsync(Guid practitionerId);
    Task AddAsync(Consultation consultation);
    Task SaveAsync();
}

public interface ITreatmentTypeRepository
{
    Task<TreatmentType?> GetAsync(Guid id);
}

public interface IPatientRepository
{
    Task<Patient?> GetAsync(Guid id);
}

public interface IPractitionerRepository
{
    Task<Practitioner?> GetAsync(Guid id);
}
