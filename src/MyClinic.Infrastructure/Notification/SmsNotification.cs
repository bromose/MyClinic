using Microsoft.Extensions.Logging;
using MyClinic.Domain.Entities;
using MyClinic.Domain.Notification;

namespace MyClinic.Infrastructure.Notification;

/// <summary>
/// SMS-baseret confirmation via en SMS-gateway.
///
/// Stub-implementation: logger to ILogger i stedet for at kalde en rigtig
/// gateway. Pædagogisk eksempel på OCP from kap. 2 §2.3.3 — SmsNotification
/// blev tilføjet *uden* at modificere EmailNotification eller selve
/// INotification-kontrakten.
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
        // Patient har pt. ingen Telefon-property — logger PatientId som proxy.
        // When Patient.Telefon tilføjes (jf. P3-18), erstattes dette med rigtig gateway-kald.
        _logger.LogInformation(
            "SMS: Confirmation sendt for consultation {ConsultationId} (patient {PatientId}) — time {Time:HH:mm dd-MM}",
            consultation.Id,
            consultation.PatientId,
            consultation.Time.From);

        return Task.CompletedTask;
    }
}
