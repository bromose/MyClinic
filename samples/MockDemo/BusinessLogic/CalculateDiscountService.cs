namespace BusinessLogic;

public class CalculateDiscountService : ICalculateDiscountService
{
    public double CalculateDiscountPercent(double price)
    {
        // Next uses an exclusive upper bound, so 81 yields values from 0 through 80.
        return Random.Shared.Next(0, 81);
    }
}