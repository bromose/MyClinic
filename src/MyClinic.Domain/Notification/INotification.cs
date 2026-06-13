using MyClinic.Domain.Entities;

namespace MyClinic.Domain.Notification;

/// <summary>
/// Kontrakt for notifications der sendes to patients når en consultation
/// oprettes, ændres eller aflyses.
///
/// Interfacet bor i Domain fordi *evnen to at notificere* er en del af
/// forretnings-modellen (jf. kap. 1 §1.3.9-10). Konkrete implementationer
/// (Email, SMS, Push, Brevpost) bor i Infrastructure og er udskifteligt
/// uden at Domain skal ændres — det er Open/Closed Principle (kap. 2 §2.3.3).
/// </summary>
public interface INotification
{
    /// <summary>
    /// Sender confirmation to patienten på en oprettet consultation.
    /// </summary>
    Task SendConfirmationAsync(Consultation consultation, CancellationToken ct = default);
}
