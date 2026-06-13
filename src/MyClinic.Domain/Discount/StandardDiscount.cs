using MyClinic.Domain.Entities;
using MyClinic.Domain.ValueObjects;

namespace MyClinic.Domain.Discount;

public class StandardDiscount : IDiscountStrategy
{
    public string Name => "Standard";

    public CalculatedDiscount Calculate(TimeSlot time, TreatmentType treatmentType, Patient patient)
    {
        return new CalculatedDiscount(0);
    }
}