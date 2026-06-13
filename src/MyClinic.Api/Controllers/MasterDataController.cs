using Microsoft.AspNetCore.Mvc;
using MyClinic.UseCases.Readers;

namespace MyClinic.Api.Controllers;

/// <summary>
/// MasterData: treatmentTypes, patients, practitioners.
/// Bruges to at slå ID'er op to brug i CreateConsultation.
/// </summary>
[ApiController]
[Route("api/masterData")]
public class MasterDataController : ControllerBase
{
    private readonly ITreatmentTypeReader _treatmentTypes;
    private readonly IPatientReader _patients;
    private readonly IPractitionerReader _practitioners;

    public MasterDataController(
        ITreatmentTypeReader treatmentTypes,
        IPatientReader patients,
        IPractitionerReader practitioners)
    {
        _treatmentTypes = treatmentTypes;
        _patients = patients;
        _practitioners = practitioners;
    }

    [HttpGet("treatmentTypes")]
    public async Task<IActionResult> GetTreatmentTypes()
        => Ok(await _treatmentTypes.GetAllAsync());

    [HttpGet("patients")]
    public async Task<IActionResult> GetPatients()
        => Ok(await _patients.GetAllAsync());

    [HttpGet("practitioners")]
    public async Task<IActionResult> GetPractitioners()
        => Ok(await _practitioners.GetAllAsync());
}
