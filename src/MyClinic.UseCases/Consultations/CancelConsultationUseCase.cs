using MyClinic.Domain.Exceptions;
using MyClinic.UseCases.Dtos;

namespace MyClinic.UseCases.Consultations;

internal sealed class CancelConsultationUseCase : ICancelConsultationUseCase
{
    private readonly IConsultationRepository _repo;

    public CancelConsultationUseCase(IConsultationRepository repo)
    {
        _repo = repo;
    }

    public async Task Execute(CancelConsultationRequest request)
    {
        var consultation = await _repo.GetAsync(request.ConsultationId)
            ?? throw new NotFoundException("Consultation not found.");

        consultation.Cancel();

        await _repo.SaveAsync();
    }
}
