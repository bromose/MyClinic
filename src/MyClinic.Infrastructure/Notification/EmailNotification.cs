using Microsoft.Extensions.Logging;
using MyClinic.Domain.Entities;
using MyClinic.Domain.Notification;

namespace MyClinic.Infrastructure.Notification;

/// <summary>
/// E-mail-based confirmation via SMTP.
///
/// Stub implementation: logs to ILogger instead of calling a real
/// SMTP server. Pedagogical example of an INotification implementation (chapter 1 §1.3.10).
///
/// In production the constructor would take an email client (SmtpClient or
/// a SaaS wrapper like SendGrid/Mailgun) as a dependency.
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
        // Patient currently has no Email property — logs PatientId as a proxy.
        // When Patient.Email is added (cf. P3-18), this is replaced with a real SMTP call.
        _logger.LogInformation(
            "EMAIL: Confirmation sent for consultation {ConsultationId} (patient {PatientId}) — time {Time:yyyy-MM-dd HH:mm}",
            consultation.Id,
            consultation.PatientId,
            consultation.Time.From);

        return Task.CompletedTask;
    }
