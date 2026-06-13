using MyClinic.Domain.Entities;

namespace MyClinic.UseCases.Notification;

/// <summary>
/// Orkestrator der sender confirmation via *alle* registrerede notifications-channels.
/// Klienter (use case-impl) injicerer denne i stedet for at injicere
/// IEnumerable&lt;INotification&gt; direkte — det indkapsler flow-logikken.
/// </summary>
public interface IConsultationNotifier
{
    Task NotifyCreatedAsync(Consultation consultation, CancellationToken ct = default);
}
