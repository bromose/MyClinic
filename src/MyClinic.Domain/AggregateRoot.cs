namespace MyClinic.Domain;

/// <summary>
/// Base class for all Entities in the domain.
/// An Entity has a unique identity (Id) that follows it throughout its entire lifecycle.
/// Two entities are equal if they have the same Id — regardless of whether their other data has changed.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; protected set; }

    public override bool Equals(object? obj)
        => obj is Entity other && Id == other.Id;

    public override int GetHashCode()
        => Id.GetHashCode();
}

/// <summary>
/// Base class for Aggregate Roots.
///
/// How to identify an Aggregate Root:
///
///   1. HAS ITS OWN LIFECYCLE — can be created and deleted independently of others.
///      → Patient exists independently of its consultations.
///      → Consultation exists independently of other consultations.
///
///   2. IS A TRANSACTION BOUNDARY — changes within the aggregate are saved as one unit.
///      → When a Consultation is completed, status + note are saved in one SaveChanges().
///
///   3. HAS ITS OWN REPOSITORY — the outside world fetches the aggregate via a repository.
///      → IConsultationRepository, IPatientRepository, etc.
///
///   4. IS REFERENCED BY ID — other aggregates hold only a Guid reference,
///      NOT an object reference. The domain must not navigate directly to
///      other aggregates.
///
/// Aggregate Roots that do NOT meet these criteria are most likely
/// just Entities that should live INSIDE another aggregate.
/// Example: TimeSlot is NOT an Aggregate Root — it is a Value Object
/// that only exists as part of Consultation.
/// </summary>
public abstract clas