using MyClinic.Domain.Entities;
using MyClinic.Domain.Enums;
using MyClinic.Domain.Exceptions;
using MyClinic.Domain.Discount;
using MyClinic.Domain.ValueObjects;
using FixtureBuilder;
using Xunit;

namespace MyClinic.Domain.Tests;

public class TimeSlotTests
{
    [Fact]
    public void GivenToBeforeFrom_WhenCreatingInterval_ThenThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            new TimeSlot(DateTime.UtcNow.AddHours(2), DateTime.UtcNow.AddHours(1)));
    }

    [Fact]
    public void GivenOverlappingIntervals_WhenCheckingOverlap_ThenReturnsTrue()
    {
        var firstInterval = new TimeSlot(DayAt(9), DayAt(10));
        var secondInterval = new TimeSlot(DayAt(9, 30), DayAt(10, 30));
        Assert.True(firstInterval.OverlapsWith(secondInterval));
        Assert.True(secondInterval.OverlapsWith(firstInterval));
    }

    [Fact]
    public void GivenAdjacentIntervals_WhenCheckingOverlap_ThenReturnsFalse()
    {
        var firstInterval = new TimeSlot(DayAt(9), DayAt(10));
        var secondInterval = new TimeSlot(DayAt(10), DayAt(11));
        Assert.False(firstInterval.OverlapsWith(secondInterval));
    }

    [Fact]
    public void GivenValidInterval_WhenReadingDuration_ThenReturnsExpectedTimespan()
    {
        var interval = new TimeSlot(DayAt(9), DayAt(10, 30));
        Assert.Equal(TimeSpan.FromMinutes(90), interval.Duration);
    }

    private DateTime DayAt(int time, int min = 0)
        => DateTime.UtcNow.AddDays(1).Date.AddHours(time).AddMinutes(min);
}

public class ConsultationTests
{
    private readonly Guid _practitionerId = Guid.NewGuid();
    private readonly ICoPaymentCalculator _coPaymentCalculator = new StubCoPaymentCalculator();

    private TimeSlot TimeRange(int fromHour, int toHour)
        => new(DateTime.UtcNow.AddDays(1).Date.AddHours(fromHour),
               DateTime.UtcNow.AddDays(1).Date.AddHours(toHour));

    private static TreatmentType NewTreatmentType()
        => new("Examination", new CoPaymentAmount(350));

    private static Patient NewPatient()
        => new("Jens Jensen", "010190-1234");

    private Consultation CreateWithoutOverlap(
        TimeSlot? time = null,
        Patient? patient = null,
        Guid? practitionerId = null)
    {
        return Consultation.Create(
            time ?? TimeRange(9, 10),
            NewTreatmentType(),
            patient ?? NewPatient(),
            practitionerId ?? _practitionerId,
            existingForPatient: Array.Empty<Consultation>(),
            existingForPractitioner: Array.Empty<Consultation>(),
            coPaymentCalculator: _coPaymentCalculator);
    }

    [Fact]
    public void GivenPlannedConsultation_WhenCancelled_ThenStatusIsCancelled()
    {
        var consultation = CreateWithoutOverlap();
        consultation.Cancel();
        Assert.Equal(ConsultationStatus.Cancelled, consultation.Status);
    }

    [Fact]
    public void GivenCompletedConsultation_WhenCancelled_ThenThrowsDomainException()
    {
        var completed = new FixtureFactory()
            .New<Consultation>()
            .CreateUninitialized()
            .With(k => k.Status, ConsultationStatus.Completed)
            .Build();

        try
        {
            completed.Cancel();
            Assert.Fail("Expected DomainException was not thrown.");
        }
        catch (DomainException)
        {
            // forventet
        }
    }

    [Fact]
    public void GivenValidInput_WhenCreatingConsultation_ThenStatusIsPlanned()
    {
        var consultation = CreateWithoutOverlap();
        Assert.Equal(ConsultationStatus.Planned, consultation.Status);
    }

    [Fact]
    public void GivenPastTime_WhenCreatingConsultation_ThenThrowsDomainException()
    {
        var fortid = new TimeSlot(DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1));
        Assert.Throws<DomainException>(() =>
            Consultation.Create(fortid, NewTreatmentType(), NewPatient(), _practitionerId,
                Array.Empty<Consultation>(), Array.Empty<Consultation>(), _coPaymentCalculator));
    }

    [Fact]
    public void GivenPatientOverlap_WhenCreatingConsultation_ThenThrowsDomainException()
    {
        var patient = NewPatient();
        var eksisterende = Consultation.Create(
            TimeRange(9, 10), NewTreatmentType(), patient, _practitionerId,
            Array.Empty<Consultation>(), Array.Empty<Consultation>(), _coPaymentCalculator);

        Assert.Throws<DomainException>(() =>
            Consultation.Create(
                TimeRange(9, 11), NewTreatmentType(), patient, Guid.NewGuid(),
                existingForPatient: new[] { eksisterende },
                existingForPractitioner: Array.Empty<Consultation>(),
                coPaymentCalculator: _coPaymentCalculator));
    }

    [Fact]
    public void GivenPractitionerOverlap_WhenCreatingConsultation_ThenThrowsDomainException()
    {
        var practitionerId = Guid.NewGuid();
        var patient = NewPatient();
        var eksisterende = Consultation.Create(
            TimeRange(9, 10), NewTreatmentType(), patient, practitionerId,
            Array.Empty<Consultation>(), Array.Empty<Consultation>(), _coPaymentCalculator);

        Assert.Throws<DomainException>(() =>
            Consultation.Create(
                TimeRange(9, 11), NewTreatmentType(), NewPatient(), practitionerId,
                existingForPatient: Array.Empty<Consultation>(),
                existingForPractitioner: new[] { eksisterende },
                coPaymentCalculator: _coPaymentCalculator));
    }

    [Fact]
    public void GivenNoOverlap_WhenCreatingConsultation_ThenSucceeds()
    {
        var patient = NewPatient();
        var practitionerId = Guid.NewGuid();
        var eksisterende = Consultation.Create(
            TimeRange(9, 10), NewTreatmentType(), patient, practitionerId,
            Array.Empty<Consultation>(), Array.Empty<Consultation>(), _coPaymentCalculator);

        var newConsultation = Consultation.Create(
            TimeRange(10, 11), NewTreatmentType(), patient, practitionerId,
            existingForPatient: new[] { eksisterende },
            existingForPractitioner: new[] { eksisterende },
            coPaymentCalculator: _coPaymentCalculator);
        Assert.NotNull(newConsultation);
    }

    [Fact]
    public void GivenCancelledExistingBooking_WhenCreatingConsultation_ThenSucceeds()
    {
        var patient = NewPatient();
        var practitionerId = Guid.NewGuid();
        var cancelled = Consultation.Create(
            TimeRange(9, 10), NewTreatmentType(), patient, practitionerId,
            Array.Empty<Consultation>(), Array.Empty<Consultation>(), _coPaymentCalculator);
        cancelled.Cancel();

        var newConsultation = Consultation.Create(
            TimeRange(9, 10), NewTreatmentType(), patient, practitionerId,
            existingForPatient: new[] { cancelled },
            existingForPractitioner: new[] { cancelled },
            coPaymentCalculator: _coPaymentCalculator);
        Assert.NotNull(newConsultation);
    }

    [Fact]
    public void GivenCompletedConsultation_WhenUpdatingTreatmentType_ThenThrowsDomainException()
    {
        var consultation = CreateWithoutOverlap();
        consultation.Complete("Test-note");
        Assert.Throws<DomainException>(() => consultation.UpdateTreatmentType(Guid.NewGuid()));
    }

    [Fact]
    public void GivenEmptyNote_WhenCompletingConsultation_ThenThrowsDomainException()
    {
        var consultation = CreateWithoutOverlap();
        Assert.Throws<DomainException>(() => consultation.Complete(""));
    }

    [Fact]
    public void GivenPlannedConsultation_WhenCompletedWithNote_ThenStatusIsCompleted()
    {
        var consultation = CreateWithoutOverlap();
        consultation.Complete("Alt gik godt");
        Assert.Equal(ConsultationStatus.Completed, consultation.Status);
        Assert.Equal("Alt gik godt", consultation.Note);
    }

    [Fact]
    public void GivenCancelledConsultation_WhenCheckingIsActive_ThenReturnsFalse()
    {
        var consultation = CreateWithoutOverlap();
        consultation.Cancel();
        Assert.False(consultation.IsActive);
    }
}

public class ConsultationCreateTests
{
    private static readonly ICoPaymentCalculator CoPaymentCalculator = new StubCoPaymentCalculator();

    [Fact]
    public void GivenEmptyPractitionerId_WhenCreatingConsultation_ThenThrowsDomainException()
    {
        var time = new TimeSlot(DateTime.UtcNow.AddDays(1), DateTime.UtcNow.AddDays(1).AddHours(1));

        Assert.Throws<DomainException>(() =>
            Consultation.Create(
                time,
                new TreatmentType("Examination", new CoPaymentAmount(200)),
                new Patient("Jens", "010190-1234"),
                Guid.Empty,
                Array.Empty<Consultation>(),
                Array.Empty<Consultation>(),
                CoPaymentCalculator));
    }
}

internal sealed class StubCoPaymentCalculator : ICoPaymentCalculator
{
    public CoPaymentAmount CalculateCoPaymentAmount(TimeSlot time, TreatmentType treatmentType, Patient patient)
        => new(treatmentType.CoPaymentAmount.Amount);
}
