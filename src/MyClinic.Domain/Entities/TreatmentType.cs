using MyClinic.Domain.Exceptions;
using MyClinic.Domain.ValueObjects;

namespace MyClinic.Domain.Entities;

/// <summary>
///     AGGREGATE ROOT: TreatmentType
///     Identified as an Aggregate Root because:
///     1. Own lifecycle — treatment types are administered independently (master data)
///     2. Transaction boundary — changes independently of consultations
///     3. Own repository — ITreatmentTypeRepository
///     4. Referenced via FK from Consultation
/// </summary>
public class TreatmentType : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public CoPaymentAmount CoPaymentAmount { get; private set; } = new(0);

    public bool RequiresCoPayment => CoPaymentAmount.Amount > 0;

    // Parameterless constructor for EF Core
    private TreatmentType()
    {
    }

    public TreatmentType(string name, CoPaymentAmount coPaymentAmount)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Treatment type must have a name.");

        Id = Guid.NewGuid();
        Name = name;
        CoPaymentAmount = coPaymentAmount;
    }

    public void UpdateCoPaymentAmount(double amount)
    {
        CoPaymentAmount = new CoPaymentAmount(amount