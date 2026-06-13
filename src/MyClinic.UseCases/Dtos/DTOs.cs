namespace MyClinic.UseCases.Dtos;

// === Request DTO'er to Use Cases (commands) ===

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

// === Response DTO'er ===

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

// === Request DTO'er to Queries ===

public record GetConsultationRequest(Guid ConsultationId);

public record SearchConsultationsRequest(
    DateTime? FromDate,
    DateTime? ToDate,
    Guid? PractitionerId,
    Guid? PatientId);

public record MonthlyStatisticsDto(int Year, int Month, int Count, decimal TotalScore);


// === Black Friday-simulation (kap. 23 — read-projection) ===
//
// Det her er en projektion, IKKE en command. Strategy-mønstret from kap. 18
// genbruges på query-siden for at vise et hypotetisk "hvad nu hvis"-scenarie
// uden at mutere consultation-aggregaterne (jf. kap. 18 §18.3.5 +
// kap. 23 §23.3.1).

public record BlackFridayReportDto(
    int NumberOfBookings,
    int NumberWithDiscount,
    double TotalDiscount);

public record DiscountProjectionDto(
    Guid ConsultationId,
    double CoPaymentAmount,
    double DiscountAmount);
