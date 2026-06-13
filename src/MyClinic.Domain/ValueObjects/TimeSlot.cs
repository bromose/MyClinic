using MyClinic.Domain.Exceptions;

namespace MyClinic.Domain.ValueObjects;

/// <summary>
/// Value Object representing a time slot.
/// Immutable and compared by value (record).
/// </summary>
public record TimeSlot
{
    public DateTime From { get; init; }
    public DateTime To { get; init; }

    // Parameterless constructor for EF Core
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
    /// Two time slots overlap if one starts before the other ends,
    /// and vice versa: From_A &lt; To_B and From_B &lt; To_A.
    /// </summary>
    public bool OverlapsWith(TimeSlot andet)
        => From < andet.To && andet.From < To;
}
