namespace MyClinic.Domain.ValueObjects;

public record CoPaymentAmount
{
    public double Amount { get; init; }

    // Parameterløs constructor to EF Core
    private CoPaymentAmount()
    {

    }

    public CoPaymentAmount(double amount)
    {
        Amount = amount;
    }

}