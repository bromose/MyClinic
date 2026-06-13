using MyClinic.Domain.Entities;
using MyClinic.Domain.ValueObjects;

namespace MyClinic.Domain.Discount;

public interface ICoPaymentCalculator
{
    CoPaymentAmount CalculateCoPaymentAmount(TimeSlot time,
        TreatmentType treatmentType,
        Patient patient);
}