using MyClinic.Domain.Entities;

namespace MyClinic.UseCases.Notification;

/// <summary>
/// Orchestrator that sends a confirmation via *all* registered notification channels.
/// Clients (use case implementations) inject this instead of injecting
/// IEnumerable&lt;INotification&gt; directly — it encapsulates the flow logic.
/// </summary>
public interface IConsultationNotifier
{
    Task NotifyCreatedAsync(Consultation consultation, CancellationToken ct = default