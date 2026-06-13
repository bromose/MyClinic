using MyClinic.UseCases.Dtos;

namespace MyClinic.UseCases.Consultations;

public interface ICancelConsultationUseCase
{
    Task Execute(CancelConsultationRequest request);
}
