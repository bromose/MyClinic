namespace MyClinic.Domain.ValueObjects;

public record CalculatedDiscount
{
    public double Amount { get; init; }

    // Parameterless constructor for EF Core
    public CalculatedDiscount()
    {
    }

    public CalculatedDiscount(double amount)
    {
        Amount = amount;
    }
}