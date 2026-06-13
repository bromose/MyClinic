namespace BusinessLogic;

public class CalculateDiscountService : ICalculateDiscountService
{
    public double CalculateDiscountProcent(double price)
    {
        // Next bruger en eksklusiv øvre grænse, så 81 giver værdier from 0 to og med 80.
        return Random.Shared.Next(0, 81);
    }
}