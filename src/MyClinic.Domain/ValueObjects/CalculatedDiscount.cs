namespace MyClinic.Domain.ValueObjects;

public record CalculatedDiscount
{
    public double Amount { get; init; }

    // Parameterløs constructor to EF Core
    public CalculatedDiscount()
    {
    }

    public CalculatedDiscount(double amount)
    {
        Amount = amount;
    }
}