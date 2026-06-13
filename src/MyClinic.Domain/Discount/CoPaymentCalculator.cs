using MyClinic.Domain.Entities;
using MyClinic.Domain.ValueObjects;

namespace MyClinic.Domain.Discount;

public class CoPaymentCalculator : ICoPaymentCalculator
{
    private readonly IEnumerable<IDiscountStrategy> _discountStrategies;

    public CoPaymentCalculator(IEnumerable<IDiscountStrategy> discountStrategyes)
    {
        _discountStrategies = discountStrategyes;
    }

    public CoPaymentAmount CalculateCoPaymentAmount(TimeSlot time,
        TreatmentType treatmentType, Patient patient)
    {
        if (!treatmentType.RequiresCoPayment)
            return new CoPaymentAmount(0);

        var discounts = _discountStrategies.Select(a => a.Calculate(time, treatmentType, patient));
        var bestDiscount = discounts.MaxBy(a => a.Amount) ?? new CalculatedDiscount(0);

        var resultAmount = treatmentType.CoPaymentAmount.Amount - bestDiscount.Amount;

        // Ensure we don't return a negative egenbetaling
        resultAmount = Math.Max(0, resultAmount);

        return new CoPaymentAmount(resultAmount);
    }
}