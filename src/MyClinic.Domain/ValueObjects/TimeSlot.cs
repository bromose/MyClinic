using MyClinic.Domain.Exceptions;

namespace MyClinic.Domain.ValueObjects;

/// <summary>
/// Value Object der repræsenterer et timeSlot.
/// Immutable og sammenlignes på value (record).
/// </summary>
public record TimeSlot
{
    public DateTime From { get; init; }
    public DateTime To { get; init; }

    // Parameterløs constructor to EF Core
    private TimeSlot() { }

    public TimeSlot(DateTime from, DateTime to)
    {
        if (to <= from)
            throw new DomainException("To-date must be after from-date.");

        From = from;
        To = to;
    }

    public TimeSpan Duration => To - From;

    /// <summary>
    /// To timeSlots overlapper hvis det ene starter før det andet slutter,
    /// og omvendt: Fra_A &lt; Til_B og Fra_B &lt; Til_A.
    /// </summary>
    public bool OverlapsWith(TimeSlot andet)
        => From < andet.To && andet.From < To;
}
