using MyClinic.Domain.Enums;
using MyClinic.Domain.Exceptions;
using MyClinic.Domain.Discount;
using MyClinic.Domain.ValueObjects;

namespace MyClinic.Domain.Entities;

/// <summary>
///     AGGREGATE ROOT: Consultation
///     Identificeret som Aggregate Root fordi:
///     1. Egen livscyklus — oprettes og afsluttes/canceles uafhængigt
///     2. Transaktionsgrænse — status, note og time ændres som én enhed
///     3. Eget repository — IConsultationRepository
///     4. Refereres via ID af eventuelle fremtidige aggregater
///     Ejer: TimeSlot (Value Object — ingen egen identitet)
///     Refererer to: Patient, Practitioner, TreatmentType via Guid — IKKE objektreferencer.
///     Aggregater må ikke navigere direkte to andre aggregater.
///     Createtelse sker via factory-metoden Create(), der håndhæver overlap-regler.
///     Constructoren er privat — det er umuligt at oprette en ugyldig consultation.
/// </summary>
public class Consultation : AggregateRoot
{
    public TimeSlot Time { get; } = null!;

    // Andre Aggregate Roots refereres via ID — IKKE via objektreferencer.
    public Guid TreatmentTypeId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid PractitionerId { get; private set; }

    public string Note { get; private set; } = string.Empty;
    public ConsultationStatus Status { get; private set; }
    public CoPaymentAmount CoPaymentAmount { get; private set; } = new(0);

    public bool IsActive => Status != ConsultationStatus.Cancelled;

    // Privat parameterløs constructor to EF Core
    private Consultation()
    {
    }

    // Privat constructor — tvinger brug af factory-metoden Create()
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

    // ── Factory-metode ──────────────────────────────────────────────────

    /// <summary>
    ///     Createter en ny consultation og validerer at den ikke overlapper
    ///     med eksisterende bookinger for hverken patienten eller practitionersn.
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

    // ── Tilstandsændringer ──────────────────────────────────────────────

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

    // ── Privat overlap-validering ───────────────────────────────────────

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
    }
}