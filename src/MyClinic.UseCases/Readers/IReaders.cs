using MyClinic.UseCases.Dtos;

namespace MyClinic.UseCases.Readers;

// Reader interfaces: client-facing, return DTOs (never domain entities).
// Implemented directly in Infrastructure (cf. ch. 11 §11.3.5 — queries go straight
// from the UseCases contract's Reader to Infrastructure, bypassing an internal use case implementation).
//
// Compare with the IRepository interfaces (in UseCases/IRepositories.cs):
// - Reader   = client ↔ DTO   (the public surface)
// - Repository = use case implementation ↔ Aggregate Root  (the internal tool)

public interface IConsultationReader
{
    Task<ConsultationDto?> GetAsync(Guid id);
    Task<IReadOnlyList<ConsultationDto>> GetAllAsync();
    Task<IReadOnlyList<ConsultationDto>> GetForMonthAsync(int year, int month);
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

// Black Friday simulation (ch. 23 — read projection).
// "Query" is kept for single-action computational handlers (CQRS style),
// whereas a "Reader" is a repository-like class with several read methods.
// Returns a hypothetical report of what the discounts would have been if
// "simulatedDate" had been the day the bookings were created. The aggregates
// are never mutated (cf. ch. 18 §18.3.5 + ch. 23 §23.3.1).
public interface IBlackFridaySimulationQuery
{
    Task<BlackFridayReportDto> Execute(DateT