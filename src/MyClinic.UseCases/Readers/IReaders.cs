using MyClinic.UseCases.Dtos;

namespace MyClinic.UseCases.Readers;

// Reader-interfaces: klient-vendt, returnerer DTO'er (aldrig domain entities).
// Implementeres direkte i Infrastructure (jf. kap. 11 §11.3.5 — queries går direkte
// from UseCases-kontraktens Reader to Infrastructure, uden om en internal use case-impl).
//
// Sammenlign med IRepository-interfaces (i UseCases/IRepositories.cs):
// - Reader   = klient ↔ DTO   (det public surface)
// - Repository = use case-impl ↔ Aggregate Root  (det internt værktøj)

public interface IConsultationReader
{
    Task<ConsultationDto?> GetAsync(Guid id);
    Task<IReadOnlyList<ConsultationDto>> GetAllAsync();
}

public interface ITreatmentTypeReader
{
    Task<IReadOnlyList<TreatmentTypeDto>> GetAllAsync();
}

public interface IPatientReader
{
    Task<IReadOnlyList<PatientDto>> GetAllAsync();
}

public interface IPractitionerReader
{
    Task<IReadOnlyList<PractitionerDto>> GetAllAsync();
}


