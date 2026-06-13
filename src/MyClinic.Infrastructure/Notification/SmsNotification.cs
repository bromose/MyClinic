using Microsoft.Extensions.Logging;
using MyClinic.Domain.Entities;
using MyClinic.Domain.Notification;

namespace MyClinic.Infrastructure.Notification;

/// <summary>
/// SMS-based confirmation via an SMS gateway.
///
/// Stub implementation: logs to ILogger instead of calling a real
/// gateway. Pedagogical example of OCP from chapter 2 §2.3.3 — SmsNotification
/// was added *without* modifying EmailNotification or the
/// INotification contract itself.
/// </summary>
internal sealed class SmsNotification : INotification
{
    private readonly ILogger<SmsNotification> _logger;

    public SmsNotification(ILogger<SmsNotification> logger)
    {
        _logger = logger;
    }

    public Task SendConfirmationAsync(Consultation consultation, CancellationToken ct = default)
    {
        // Patient currently has no Phone property — logs PatientId as a proxy.
        // When Patient.Phone is added (cf. P3-18), this is replaced with a real gateway call.
        _logger.LogInformation(
            "SMS: Confirmation sent for consultation {ConsultationId} (patient {PatientId}) — time {Time:HH:mm dd-MM}",
            consultation.Id,
            consultation.PatientId,
            consultation.Time.From);

        return Task.CompletedTask;
    }
}
