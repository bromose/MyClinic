using MyClinic.Domain.Entities;
using MyClinic.Domain.Notification;

namespace MyClinic.UseCases.Notification;

/// <summary>
/// Orchestrator implementation: calls all registered INotification channels in parallel.
///
/// Example of polymorphism via DI (ch. 1 §1.3.10 + ch. 2 §2.3.3 OCP):
/// the container supplies all INotification implementations via
/// IEnumerable&lt;INotification&gt;. When a new channel is added (e.g. PushNotification
/// or PostalMailNotification), it is registered in the Composition Root and
/// included automatically — ConsultationNotifier does not change.
/// </summary>
internal sealed class ConsultationNotifier : IConsultationNotifier
{
    private readonly IEnumerable<INotification> _channels;

    public ConsultationNotifier(IEnumerable<INotification> channels)
    {
        _channels = channels;
    }

    public Task NotifyCreatedAsync(Consultation consultation, CancellationToken ct = default)
        => Task.WhenAll(_channels.Select(n => n.SendConfirmationAsync(co