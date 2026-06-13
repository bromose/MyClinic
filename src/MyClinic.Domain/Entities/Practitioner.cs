using MyClinic.Domain.Exceptions;

namespace MyClinic.Domain.Entities;

/// <summary>
/// AGGREGATE ROOT: Practitioner
///
/// Identified as an Aggregate Root because:
///   1. Own lifecycle — the practitioner exists independently of their consultations
///   2. Transaction boundary — practitioner data changes independently
///   3. Own repository — IPractitionerRepository
///   4. Referenced via FK from Consultation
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
   