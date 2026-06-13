using MyClinic.Domain.Entities;

namespace MyClinic.Domain.Notification;

/// <summary>
/// Contract for notifications sent to patients when a consultation
/// is created, changed or cancelled.
///
/// The interface lives in Domain because *the ability to notify* is part of
/// the business model (cf. ch. 1 §1.3.9-10). Concrete implementations
/// (Email, SMS, Push, postal mail) live in Infrastructure and can be swapped
/// without changing Domain — that is the Open/Closed Principle (ch. 2 §2.3.3).
/// </summary>
public interface INotification
{
    /// <summary>
    /// Sends a confirmation to the patient for a newly created consultation.
    /// </summary>
    Task SendConfirmationAsync(Consultation consultation, CancellationToken ct = default)