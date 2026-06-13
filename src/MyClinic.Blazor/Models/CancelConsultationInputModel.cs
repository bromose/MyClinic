using System.ComponentModel.DataAnnotations;

namespace MyClinic.Blazor.Models;

public class CancelConsultationInputModel
{
    [Required]
    public Guid? ConsultationId { get; set; }
}
