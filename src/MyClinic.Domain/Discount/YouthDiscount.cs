using MyClinic.Domain.Entities;
using MyClinic.Domain.ValueObjects;

namespace MyClinic.Domain.Discount;

public class YouthDiscount : IDiscountStrategy
{
    private readonly int _maxYouthAge = 18;
    private readonly double _discountPercentage = 10;

    public string Name => "Ungdoms-discount";

    public CalculatedDiscount Calculate(TimeSlot time, TreatmentType treatmentType, Patient patient)
    {
        if (!treatmentType.RequiresCoPayment) return new CalculatedDiscount(0);

        var age = new CprNumber(patient.CprNumber).Age;

        if (age > _maxYouthAge) return new CalculatedDiscount(0);

        var discount = treatmentType.CoPaymentAmount.Amount * _discountPercentage / 100;
        return new CalculatedDiscount(discount);
    }
}