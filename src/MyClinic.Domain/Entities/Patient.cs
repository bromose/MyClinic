using MyClinic.Domain.Exceptions;

namespace MyClinic.Domain.Entities;

/// <summary>
/// AGGREGATE ROOT: Patient
///
/// Identified as an Aggregate Root because:
///   1. Own lifecycle — the patient exists independently of its consultations
///   2. Transaction boundary — patient data changes independently of consultations
///   3. Own repository — IPatientRepository
///   4. Referenced via FK from Consultation (Consultation does NOT own the patient)
/// </summary>
public class Patient : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public string CprNumber { get; private set; } = string.Empty;

    private Patient() { }

    public Patient(string name, string cprNumber)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Patient must have a name.");
        if (string.IsNullOrWhiteSpace(cprNumber))
            throw new DomainException("CPR number is required.");

        Id = Guid.NewGuid();
        Name = name;
        CprNumber = cprNumber;
