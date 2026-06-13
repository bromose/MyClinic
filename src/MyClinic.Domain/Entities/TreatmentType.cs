using MyClinic.Domain.Exceptions;
using MyClinic.Domain.ValueObjects;

namespace MyClinic.Domain.Entities;

/// <summary>
///     AGGREGATE ROOT: TreatmentType
///     Identificeret som Aggregate Root fordi:
///     1. Egen livscyklus — treatmentTypes administreres uafhængigt (masterData)
///     2. Transaktionsgrænse — ændres uafhængigt af consultations
///     3. Eget repository — ITreatmentTypeRepository
///     4. Refereres via FK from Consultation
/// </summary>
public class TreatmentType : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;


    // Parameterløs constructor to EF Core
    private TreatmentType()
    {
    }

    public TreatmentType(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Treatment type must have a name.");

        Id = Guid.NewGuid();
        Name = name;
    }


}