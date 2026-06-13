using MyClinic.Domain.Entities;
using MyClinic.Domain.ValueObjects;

namespace MyClinic.Domain.Discount
{
    public interface IDiscountStrategy
    {
        string Name { get; }

        CalculatedDiscount Calculate(TimeSlot time,
            TreatmentType treatmentType,
            Patient patient);
    }

    // Concrete strategies
}