using MyClinic.UseCases.Dtos;

namespace MyClinic.UseCases.Consultations;

public interface ICreateConsultationUseCase
{
    Task Execute(CreateConsultationRequest request);
}
