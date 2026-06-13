using System.ComponentModel.DataAnnotations;

namespace MyClinic.Blazor.Models;

public class CompleteConsultationInputModel
{
    [Required]
    public Guid? ConsultationId { get; set; }

    [Required(ErrorMessage = "Note is required.")]
    [MinLength(2, ErrorMessage = "Note must be at least 2 characters.")]
    public string Note { get; set; } = string.Empty;
}
