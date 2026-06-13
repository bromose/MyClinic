using MyClinic.Domain.Entities;
using MyClinic.Domain.Exceptions;
using MyClinic.Domain.Discount;
using MyClinic.Domain.ValueObjects;
using MyClinic.UseCases.Dtos;
using MyClinic.UseCases.Notification;

namespace MyClinic.UseCases.Consultations;

internal sealed class CreateConsultationUseCase : ICreateConsultationUseCase
{
    private readonly IConsultationRepository _consultationRepo;
    private readonly ITreatmentTypeRepository _treatmentTypeRepo;
    private readonly IPatientRepository _patientRepo;
    private readonly IPractitionerRepository _practitionerRepo;
    private readonly ICoPaymentCalculator _coPaymentCalculator;
    private readonly IConsultationNotifier _notifier;

    public CreateConsultationUseCase(
        IConsultationRepository consultationRepo,
        ITreatmentTypeRepository treatmentTypeRepo,
        IPatientRepository patientRepo,
        IPractitionerRepository practitionerRepo,
        ICoPaymentCalculator coPaymentCalculator,
        IConsultationNotifier notifier)
    {
        _consultationRepo = consultationRepo;
        _treatmentTypeRepo = treatmentTypeRepo;
        _patientRepo = patientRepo;
        _practitionerRepo = practitionerRepo;
        _coPaymentCalculator = coPaymentCalculator;
        _notifier = notifier;
    }

    public async Task Execute(CreateConsultationRequest request)
    {
        // 1. Materialize: verify that the referenced aggregates exist
        var treatmentType = await _treatmentTypeRepo.GetAsync(request.TreatmentTypeId)
                               ?? throw new NotFoundException("Treatment type not found.");
        var patient = await _patientRepo.GetAsync(request.PatientId)
                      ?? throw new NotFoundException("Patient not found.");
        _ = await _practitionerRepo.GetAsync(request.PractitionerId)
            ?? throw new NotFoundException("Practitioner not found.");

        var patientBookings = await _consultationRepo.GetForPatientAsync(request.PatientId);
        var practitionerBookings = await _consultationRepo.GetForPractitionerAsync(request.PractitionerId);

        // 2. Business logic via factory method on the Aggregate Root
        //    Consultation receives Guids — NOT object references.
        var time = new TimeSlot(request.From, request.To);
        var consultation = Consultation.Create(
            time,
            treatmentType,
            patient,
            request.PractitionerId,
            patientBookings,
            practitionerBookings,
            _coPaymentCalculator
            );

        // 3. Persist
        await _consultationRepo.AddAsync(consultation);
        await _consultationRepo.SaveAsync();

        // 4. Notify on all registered channels (ch. 2 §2.3.3 OCP — new
        //    channels are added without changing this code).
        await _notifier.NotifyCreatedAsync(consultation);
    }
}
