namespace MyClinic.UseCases.Dtos;

// === Request DTOs for Use Cases (commands) ===

public record CreateConsultationRequest(
    DateTime From,
    DateTime To,
    Guid TreatmentTypeId,
    Guid PatientId,
    Guid PractitionerId);

public record CompleteConsultationRequest(
    Guid ConsultationId,
    string Note);

public record CancelConsultationRequest(
    Guid ConsultationId);

// === Response DTOs ===

public record ConsultationDto(
    Guid Id,
    DateTime From,
    DateTime To,
    Guid TreatmentTypeId,
    string TreatmentTypeName,
    Guid PatientId,
    string PatientName,
    Guid PractitionerId,
    string PractitionerName,
    string Status,
    string? Note);

public record TreatmentTypeDto(
    Guid Id,
    string Name);

public record PatientDto(
    Guid Id,
    string Name);

public record PractitionerDto(
    Guid Id,
    string Name,
    string Specialty);

// === Request DTOs for Queries ===

public record GetConsultationRequest(Guid ConsultationId);

public record SearchConsultationsRequest(
    DateTime? FromDate,
    DateTime? ToDate,
    Guid? PractitionerId,
    Guid? PatientId);

public record MonthlyStatisticsDto(int Year, int Month, int Count, decimal TotalScore);


// === Black Friday simulation (ch. 23 — read projection) ===
//
// This is a projection, NOT a command. The Strategy pattern from ch. 18
// is reused on the query side to show a hypothetical "what if" scenario
// without mutating the consultation aggregates (cf. ch. 18 §18.3.5 +
// ch. 23 §23.3.1).

public record BlackFridayReportDto(
    int NumberOfBookings,
    int NumberWithDiscount,
    double TotalDiscount);

public record DiscountProjectionDto(
    Guid ConsultationId,
    double CoPaymentAmount,
    double DiscountAmount);
