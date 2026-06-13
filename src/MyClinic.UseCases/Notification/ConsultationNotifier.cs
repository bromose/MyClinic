using MyClinic.Domain.Entities;
using MyClinic.Domain.Notification;

namespace MyClinic.UseCases.Notification;

/// <summary>
/// Orkestrator-impl: kalder alle registrerede INotification-channels parallelt.
///
/// Eksempel på polymorfi via DI (kap. 1 §1.3.10 + kap. 2 §2.3.3 OCP):
/// containeren leverer alle INotification-implementationer via
/// IEnumerable&lt;INotification&gt;. When en ny kanal tilføjes (fx PushNotification
/// eller PostalMailNotification), registreres den i Composition Root og
/// inkluderes automatisk — ConsultationNotifier ændres ikke.
/// </summary>
internal sealed class ConsultationNotifier : IConsultationNotifier
{
    private readonly IEnumerable<INotification> _channels;

    public ConsultationNotifier(IEnumerable<INotification> channels)
    {
        _channels = channels;
    }

    public Task NotifyCreatedAsync(Consultation consultation, CancellationToken ct = default)
        => Task.WhenAll(_channels.Select(n => n.SendConfirmationAsync(consultation, ct)));
}
