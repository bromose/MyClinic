using Moq;
using Xunit;
using MyClinic.Domain.Entities;
using MyClinic.Domain.Exceptions;
using MyClinic.Domain.Discount;
using MyClinic.Domain.ValueObjects;
using MyClinic.UseCases.Dtos;
using MyClinic.UseCases;
using MyClinic.UseCases.Consultations;
using MyClinic.UseCases.Notification;

namespace MyClinic.UseCases.Tests;

public class CreateConsultationUseCaseTests
{
    private readonly Mock<IConsultationRepository> _mockConsultationRepo = new();
    private readonly Mock<ITreatmentTypeRepository> _mockTreatmentTypeRepo = new();
    private readonly Mock<IPatientRepository> _mockPatientRepo = new();
    private readonly Mock<IPractitionerRepository> _mockPractitionerRepo = new();
    private readonly Mock<ICoPaymentCalculator> _mockCoPaymentCalculator = new();
    private readonly Mock<IConsultationNotifier> _mockNotifier = new();

    private CreateConsultationUseCase CreateSut() => new(
        _mockConsultationRepo.Object,
        _mockTreatmentTypeRepo.Object,
        _mockPatientRepo.Object,
        _mockPractitionerRepo.Object,
        _mockCoPaymentCalculator.Object,
        _mockNotifier.Object);

    private static TreatmentType NewTreatmentType(double amount = 300)
        => new("Examination", new CoPaymentAmount(amount));

    private static Patient NewPatient()
        => new("Jens", "010190-1234");

    private static Domain.ValueObjects.TimeSlot TimeRange(DateTime start, DateTime end)
        => new(start, end);

    private void SetupCoPayment(double amount = 0)
    {
        _mockCoPaymentCalculator
            .Setup(r => r.CalculateCoPaymentAmount(It.IsAny<Domain.ValueObjects.TimeSlot>(), It.IsAny<TreatmentType>(), It.IsAny<Patient>()))
            .Returns(new CoPaymentAmount(amount));
    }

    [Fact]
    public async Task GivenValidRequest_WhenExecutingUseCase_ThenAddsConsultationAndSaves()
    {
        var typeId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var practitionerId = Guid.NewGuid();

        _mockTreatmentTypeRepo.Setup(r => r.GetAsync(typeId))
            .ReturnsAsync(NewTreatmentType());
        _mockPatientRepo.Setup(r => r.GetAsync(patientId))
            .ReturnsAsync(NewPatient());
        _mockPractitionerRepo.Setup(r => r.GetAsync(practitionerId))
            .ReturnsAsync(new Practitioner("Dr. Pia", "General practice"));
        _mockConsultationRepo.Setup(r => r.GetForPatientAsync(patientId))
            .ReturnsAsync(new List<Consultation>());
        _mockConsultationRepo.Setup(r => r.GetForPractitionerAsync(practitionerId))
            .ReturnsAsync(new List<Consultation>());
        SetupCoPayment();

        var request = new CreateConsultationRequest(
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(1).AddHours(1),
            typeId, patientId, practitionerId);

        await CreateSut().Execute(request);

        _mockConsultationRepo.Verify(r => r.AddAsync(It.IsAny<Consultation>()), Times.Once);
        _mockConsultationRepo.Verify(r => r.SaveAsync(), Times.Once);
        _mockNotifier.Verify(
            n => n.NotifyCreatedAsync(It.IsAny<Consultation>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GivenUnknownTreatmentType_WhenExecutingUseCase_ThenThrowsNotFoundException()
    {
        _mockTreatmentTypeRepo.Setup(r => r.GetAsync(It.IsAny<Guid>()))
            .ReturnsAsync((TreatmentType?)null);
        SetupCoPayment();

        var request = new CreateConsultationRequest(
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(1).AddHours(1),
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        await Assert.ThrowsAsync<NotFoundException>(() => CreateSut().Execute(request));
    }

    [Fact]
    public async Task GivenPatientOverlap_WhenExecutingUseCase_ThenThrowsDomainException()
    {
        var typeId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var practitionerId1 = Guid.NewGuid();
        var practitionerId2 = Guid.NewGuid();

        var start = DateTime.UtcNow.AddDays(1).Date.AddHours(9);
        var end = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var treatmentType = NewTreatmentType();
        var patient = NewPatient();
        var coPaymentCalculator = Mock.Of<ICoPaymentCalculator>(r =>
            r.CalculateCoPaymentAmount(It.IsAny<Domain.ValueObjects.TimeSlot>(), It.IsAny<TreatmentType>(), It.IsAny<Patient>()) == new CoPaymentAmount(0));

        var existing = Consultation.Create(
            TimeRange(start, end),
            treatmentType, patient, practitionerId1,
            Array.Empty<Consultation>(), Array.Empty<Consultation>(), coPaymentCalculator);

        _mockTreatmentTypeRepo.Setup(r => r.GetAsync(typeId))
            .ReturnsAsync(treatmentType);
        _mockPatientRepo.Setup(r => r.GetAsync(patientId))
            .ReturnsAsync(patient);
        _mockPractitionerRepo.Setup(r => r.GetAsync(practitionerId2))
            .ReturnsAsync(new Practitioner("Dr. Lars", "Orthopedics"));
        _mockConsultationRepo.Setup(r => r.GetForPatientAsync(patientId))
            .ReturnsAsync(new List<Consultation> { existing });
        _mockConsultationRepo.Setup(r => r.GetForPractitionerAsync(practitionerId2))
            .ReturnsAsync(new List<Consultation>());
        SetupCoPayment();

        var request = new CreateConsultationRequest(
            start.AddMinutes(30), end.AddMinutes(30),
            typeId, patientId, practitionerId2);

        await Assert.ThrowsAsync<DomainException>(() => CreateSut().Execute(request));
        _mockConsultationRepo.Verify(r => r.AddAsync(It.IsAny<Consultation>()), Times.Never);
    }
}

public class CompleteConsultationUseCaseTests
{
    [Fact]
    public async Task GivenValidRequest_WhenExecutingUseCase_ThenCompletesConsultation()
    {
        var consultation = Consultation.Create(
            new Domain.ValueObjects.TimeSlot(
                DateTime.UtcNow.AddDays(1), DateTime.UtcNow.AddDays(1).AddHours(1)),
            new TreatmentType("Follow-up", new CoPaymentAmount(100)),
            new Patient("Jens", "010190-1234"),
            Guid.NewGuid(),
            Array.Empty<Consultation>(), Array.Empty<Consultation>(),
            Mock.Of<ICoPaymentCalculator>(r =>
                r.CalculateCoPaymentAmount(It.IsAny<Domain.ValueObjects.TimeSlot>(), It.IsAny<TreatmentType>(), It.IsAny<Patient>()) == new CoPaymentAmount(0)));

        var mockRepo = new Mock<IConsultationRepository>();
        mockRepo.Setup(r => r.GetAsync(consultation.Id)).ReturnsAsync(consultation);

        var useCase = new CompleteConsultationUseCase(mockRepo.Object);
        await useCase.Execute(new CompleteConsultationRequest(consultation.Id, "All good"));

        Assert.Equal(Domain.Enums.ConsultationStatus.Comp