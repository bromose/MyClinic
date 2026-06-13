using Microsoft.Extensions.Logging;
using MyClinic.Domain.Entities;
using MyClinic.Domain.Notification;

namespace MyClinic.Infrastructure.Notification;

/// <summary>
/// E-mail-baseret confirmation via SMTP.
///
/// Stub-implementation: logger to ILogger i stedet for at kalde en rigtig
/// SMTP-server. Pædagogisk eksempel på en INotification-impl (kap. 1 §1.3.10).
///
/// I produktion ville konstruktøren tage en IEmailKlient (SmtpClient eller
/// en SaaS-wrapper som SendGrid/Mailgun) som dependency.
/// </summary>
internal sealed class EmailNotification : INotification
{
    private readonly ILogger<EmailNotification> _logger;

    public EmailNotification(ILogger<EmailNotification> logger)
    {
        _logger = logger;
    }

    public Task SendConfirmationAsync(Consultation consultation, CancellationToken ct = default)
    {
        // Patient har pt. ingen Email-property — logger PatientId som proxy.
        // When Patient.Email tilføjes (jf. P3-18), erstattes dette med rigtig SMTP-kald.
        _logger.LogInformation(
            "EMAIL: Confirmation sendt for consultation {ConsultationId} (patient {PatientId}) — time {Time:yyyy-MM-dd HH:mm}",
            consultation.Id,
            consultation.PatientId,
            consultation.Time.From);

        return Task.CompletedTask;
    }
}
