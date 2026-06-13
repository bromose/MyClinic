using MyClinic.Domain.Entities;
using MyClinic.Domain.ValueObjects;

namespace MyClinic.Domain.Discount;

public class BlackFridayDiscount : IDiscountStrategy
{
    private readonly double _discountPercentage = 20;

    public string Name => "Black Friday discount";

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
        // Start at 1 November
        var november1 = new DateTime(year, 11, 1);

        // Work out how many days until the first Friday
        // DayOfWeek.Friday is 5.
        // We use the (7 + target - start) % 7 formula to find the distance
        var daysToFirstFriday = ((int)DayOfWeek.Friday - (int)november1.DayOfWeek + 7) % 7;

        // The first Friday of the month
        var firstFriday = 1 + daysToFirstFriday;

        // Black Friday is the fourth Friday (first Friday + 3 weeks)
        return firstFriday + 21;
    }
}