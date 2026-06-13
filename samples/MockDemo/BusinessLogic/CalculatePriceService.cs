namespace BusinessLogic;

public class CalculatePriceService
{
    private readonly ICalculateDiscountService _discountService;

    public CalculatePriceService(ICalculateDiscountService discountService)
    {
        // The dependency is injected so the service can be tested with a mock instead of the real discount service.
        _discountService = discountService;
    }
    public double CalculatePriceWithDiscount(double price)
    {
        // The discount comes from the dependency. In the test, the mock controls this value.
        var discountPercent = _discountService.CalculateDiscountPercent(price);
        var priceWithDiscount = price * (1 - discountPercent / 100);
        return priceWithDiscount;
    }
}