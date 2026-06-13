using MyClinic.UseCases.Dtos;

namespace MyClinic.UseCases.Consultations;

public interface ICompleteConsultationUseCase
{
    Task Execute(CompleteConsultationRequest request);
}
