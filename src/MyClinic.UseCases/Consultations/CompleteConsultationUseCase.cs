using MyClinic.Domain.Exceptions;
using MyClinic.UseCases.Dtos;

namespace MyClinic.UseCases.Consultations;

internal sealed class CompleteConsultationUseCase : ICompleteConsultationUseCase
{
    private readonly IConsultationRepository _repo;

    public CompleteConsultationUseCase(IConsultationRepository repo)
    {
        _repo = repo;
    }

    public async Task Execute(CompleteConsultationRequest request)
    {
        var consultation = await _repo.GetAsync(request.ConsultationId)
            ?? throw new NotFoundException("Consultation not found.");

        consultation.Complete(request.Note);

        await _repo.SaveAsync();
    }
}
