using MyClinic.Domain.Enums;
using MyClinic.Domain.Exceptions;
using MyClinic.Domain.Discount;
using MyClinic.Domain.ValueObjects;

namespace MyClinic.Domain.Entities;

/// <summary>
///     AGGREGATE ROOT: Consultation
///     Identified as an Aggregate Root because:
///     1. Own lifecycle — created and completed/cancelled independently
///     2. Transaction boundary — status, note and time change as one unit
///     3. Own repository — IConsultationRepository
///     4. Referenced by ID from any future aggregates
///     Owns: TimeSlot (Value Object — no identity of its own)
///     References: Patient, Practitioner, TreatmentType via Guid — NOT object references.
///     Aggregates must not navigate directly to other aggregates.
///     Creation happens via the factory method Create(), which enforces overlap rules.
///     The constructor is private — it is impossible to create an invalid consultation.
/// </summary>
public class Consultation : AggregateRoot
{
    public TimeSlot Time { get; } = null!;

    // Other Aggregate Roots are referenced by ID — NOT by object references.
    public Guid TreatmentTypeId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid PractitionerId { get; private set; }

    public string Note { get; private set; } = string.Empty;
    public ConsultationStatus Status { get; private set; }
    public CoPaymentAmount CoPaymentAmount { get; private set; } = new(0);

    public bool IsActive => Status != ConsultationStatus.Cancelled;

    // Private parameterless constructor for EF Core
    private Consultation()
    {
    }

    // Private constructor — forces use of the factory method Create()
    private Consultation(
        TimeSlot time,
        Guid treatmentTypeId,
        Guid patientId,
        Guid practitionerId)
    {
        if (time.From < DateTime.UtcNow)
            throw new DomainException("A consultation cannot be created in the past.");

        Id = Guid.NewGuid();
        Time = time;
        TreatmentTypeId = treatmentTypeId != Guid.Empty
            ? treatmentTypeId
            : throw new DomainException("TreatmentTypeId is required.");
        PatientId = patientId != Guid.Empty
            ? patientId
            : throw new DomainException("PatientId is required.");
        PractitionerId = practitionerId != Guid.Empty
            ? practitionerId
            : throw new DomainException("PractitionerId is required.");
        Status = ConsultationStatus.Planned;
    }

    // ── Factory method ──────────────────────────────────────────────────

    /// <summary>
    ///     Creates a new consultation and validates that it does not overlap
    ///     with existing bookings for either the patient or the practitioner.
    /// </summary>
    public static Consultation Create(
        TimeSlot time,
        TreatmentType treatmentType,
        Patient patient,
        Guid practitionerId,
        IEnumerable<Consultation> existingForPatient,
        IEnumerable<Consultation> existingForPractitioner,
        ICoPaymentCalculator coPaymentCalculator)
    {
        var consultation = new Consultation(time, treatmentType.Id, patient.Id, practitionerId);

        consultation.ValidateNoOverlap(existingForPatient, existingForPractitioner);
        consultation.CoPaymentAmount =
            coPaymentCalculator.CalculateCoPaymentAmount(time,
                treatmentType,
                patient);

        return consultation;
    }

    // ── State changes ───────────────────────────────────────────────────

    public void UpdateTreatmentType(Guid newTreatmentTypeId)
    {
        if (Status == ConsultationStatus.Completed)
            throw new DomainException("Cannot change type on a completed consultation.");

        TreatmentTypeId = newTreatmentTypeId != Guid.Empty
            ? newTreatmentTypeId
            : throw new DomainException("TreatmentTypeId is required.");
    }

    public void Cancel()
    {
        if (Status == ConsultationStatus.Completed)
            throw new DomainException("Cannot cancel a completed consultation.");

        Status = ConsultationStatus.Cancelled;
    }

    public void Complete(string note)
    {
        if (Status != ConsultationStatus.Planned)
            throw new DomainException("Only planned consultations can be completed.");

        if (string.IsNullOrWhiteSpace(note))
            throw new DomainException("Completion requires a note.");

        Note = note;
        Status = ConsultationStatus.Completed;
    }

    // ── Private overlap validation ──────────────────────────────────────

    private void ValidateNoOverlap(
        IEnumerable<Consultation> existingForPatient,
        IEnumerable<Consultation> existingForPractitioner)
    {
        var patientOverlap = existingForPatient
            .Where(k => k.Id != Id)
            .Where(k => k.IsActive)
            .FirstOrDefault(k => Time.OverlapsWith(k.Time));

        if (patientOverlap is not null)
            throw new DomainException(
                $"The patient already has a booking "
                + $"({patientOverlap.Time.From:HH:mm}-{patientOverlap.Time.To:HH:mm}) "
                + $"that overlaps the requested time.");

        var practitionerOverlap = existingForPractitioner
            .Where(k => k.Id != Id)
            .Where(k => k.IsActive)
            .FirstOrDefault(k => Time.OverlapsWith(k.Time));

        if (practitionerOverlap is not null)
            throw new DomainException(
                $"The practitioner already has a booking "
                + $"({practitionerOverlap.Time.From:HH:mm}-{practitionerOverlap.Time.To:HH:mm}) "
                + $"that overlaps the requested time.");
  