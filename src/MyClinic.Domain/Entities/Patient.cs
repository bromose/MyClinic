using MyClinic.Domain.Exceptions;

namespace MyClinic.Domain.Entities;

/// <summary>
/// AGGREGATE ROOT: Patient
///
/// Identificeret som Aggregate Root fordi:
///   1. Egen livscyklus — patienten eksisterer uafhængigt af sine consultations
///   2. Transaktionsgrænse — patientdata ændres uafhængigt af consultations
///   3. Eget repository — IPatientRepository
///   4. Refereres via FK from Consultation (Consultation ejer IKKE patienten)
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
    }
}
