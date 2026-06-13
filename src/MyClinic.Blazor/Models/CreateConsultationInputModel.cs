using System.ComponentModel.DataAnnotations;

namespace MyClinic.Blazor.Models;

public class CreateConsultationInputModel : IValidatableObject
{
    [Required]
    public DateTime? From { get; set; }

    [Required]
    public DateTime? To { get; set; }

    [Required]
    public Guid? TreatmentTypeId { get; set; }

    [Required]
    public Guid? PatientId { get; set; }

    [Required]
    public Guid? PractitionerId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From is not null && To is not null && To <= From)
        {
            yield return new ValidationResult(
                "End time must be after start time.",
                new[] { nameof(To) });
        }
    }
}
