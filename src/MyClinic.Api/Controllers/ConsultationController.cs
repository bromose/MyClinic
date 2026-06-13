using Microsoft.AspNetCore.Mvc;
using MyClinic.UseCases.Dtos;
using MyClinic.UseCases.Consultations;
using MyClinic.UseCases.Readers;

namespace MyClinic.Api.Controllers;

[ApiController]
[Route("api/consultations")]
public class ConsultationController : ControllerBase
{
    private readonly ICreateConsultationUseCase _createUC;
    private readonly ICompleteConsultationUseCase _completeUC;
    private readonly ICancelConsultationUseCase _cancelUC;
    private readonly IConsultationReader _reader;

    public ConsultationController(
        ICreateConsultationUseCase createUC,
        ICompleteConsultationUseCase afslutUC,
        ICancelConsultationUseCase cancelUC,
        IConsultationReader reader)
    {
        _createUC = createUC;
        _completeUC = afslutUC;
        _cancelUC = cancelUC;
        _reader = reader;
    }

    /// <summary>
    /// Create en ny consultation.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create(CreateConsultationRequest request)
    {
        await _createUC.Execute(request);
        return Ok();
    }

    /// <summary>
    /// Get alle consultations.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var result = await _reader.GetAllAsync();
        return Ok(result);
    }

    /// <summary>
    /// Get en consultation via ID.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var dto = await _reader.GetAsync(id);
        return dto is null ? NotFound() : Ok(dto);
    }

    /// <summary>
    /// Complete en consultation med et note.
    /// </summary>
    [HttpPut("{id}/complete")]
    public async Task<IActionResult> Complete(Guid id, CompleteConsultationRequest request)
    {
        await _completeUC.Execute(request with { ConsultationId = id });
        return NoContent();
    }

    /// <summary>
    /// Cancel en consultation.
    /// </summary>
    [HttpPut("{id}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        await _cancelUC.Execute(new CancelConsultationRequest(id));
        return NoContent();
    }
}
