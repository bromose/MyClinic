namespace BusinessLogic;

public class CalculatePriceService
{
    private readonly ICalculateDiscountService _beregnDiscountService;

    public CalculatePriceService(ICalculateDiscountService beregnDiscountService)
    {
        // Afhængigheden injiceres, så servicen kan testes med en mock i stedet for den rigtige discount service.
        _beregnDiscountService = beregnDiscountService;
    }
    public double CalculatePriceWithDiscount(double price)
    {
        // Discountten hentes from afhængigheden. I testen bestemmer mocken denne value.
        var discountProcent = _beregnDiscountService.CalculateDiscountProcent(price);
        var priceWithDiscount = price * (1 - discountProcent / 100);
        return priceWithDiscount;
    }
}