using MyClinic.Domain.Entities;
using MyClinic.Domain.ValueObjects;

namespace MyClinic.Domain.Discount;

public class BlackFridayDiscount : IDiscountStrategy
{
    private readonly double _discountPercentage = 20;

    public string Name => "Black Friday-discount";

    public CalculatedDiscount Calculate(TimeSlot time, TreatmentType treatmentType, Patient patient)
    {
        if (!treatmentType.RequiresCoPayment) return new CalculatedDiscount(0);

        if(!IsBlackFridayDay(time.From)) return new CalculatedDiscount(0);

        var discount = treatmentType.CoPaymentAmount.Amount * _discountPercentage / 100;

        return new CalculatedDiscount(discount);
    }

    private bool IsBlackFridayDay(DateTime time)
    {
        var today = time.Date;
        return today.Month == 11 && today.Day == BlackFridayDay(today.Year);
    }

    private static int BlackFridayDay(int year)
    {
        // Start ved 1. november
        var november1 = new DateTime(year, 11, 1);

        // Find ud af hvor mange dage der er to den første fredag
        // DayOfWeek.Friday er 5. 
        // Vi bruger (7 + mål - start) % 7 formlen for at finde afstanden
        var daysToFirstFriday = ((int)DayOfWeek.Friday - (int)november1.DayOfWeek + 7) % 7;

        // Den første fredag i måneden
        var firstFriday = 1 + daysToFirstFriday;

        // Black Friday er den fjerde fredag (første fredag + 3 uger)
        return firstFriday + 21;
    }
}