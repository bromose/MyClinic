using MyClinic.Domain.Exceptions;

namespace MyClinic.Domain.Entities;

/// <summary>
/// AGGREGATE ROOT: Practitioner
///
/// Identificeret som Aggregate Root fordi:
///   1. Egen livscyklus — practitionersn eksisterer uafhængigt af sine consultations
///   2. Transaktionsgrænse — practitionerdata ændres uafhængigt
///   3. Eget repository — IPractitionerRepository
///   4. Refereres via FK from Consultation
/// </summary>
public class Practitioner : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public string Specialty { get; private set; } = string.Empty;

    private Practitioner() { }

    public Practitioner(string name, string specialty)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Practitioner must have a name.");

        Id = Guid.NewGuid();
        Name = name;
        Specialty = specialty ?? string.Empty;
    }
}
