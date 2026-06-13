namespace MyClinic.Domain.ValueObjects;

public record CoPaymentAmount
{
    public double Amount { get; init; }

    // Parameterless constructor for EF Core
    private CoPaymentAmount()
    {

    }

    public CoPaymentAmount(double amount)
    {
        Amount = amount;
    }

}