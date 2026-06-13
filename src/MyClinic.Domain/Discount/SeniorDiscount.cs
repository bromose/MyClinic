using MyClinic.Domain.Entities;
using MyClinic.Domain.ValueObjects;

namespace MyClinic.Domain.Discount;

public class SeniorDiscount : IDiscountStrategy
{
    private readonly int _minSeniorAge = 60;
    private readonly double _discountPercentage = 15;
    public string Name => "Senior discount";

    public CalculatedDiscount Calculate(TimeSlot time, TreatmentType treatmentType, Patient patient)
    {
        if (!treatmentType.RequiresCoPayment) return new CalculatedDiscount(0);

        var age = new CprNumber(patient.CprNumber).Age;

        if (age < _minSeniorAge) return new CalculatedDiscount(0);

        var discount = treatmentType.CoPaymentAmount.Amount * _discountPercentage / 100;
        return new CalculatedDiscount(discount);
    }
}