using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyClinic.Domain.Entities;

namespace MyClinic.Infrastructure.Configurations;

public class TreatmentTypeConfiguration : IEntityTypeConfiguration<TreatmentType>
{
    public void Configure(EntityTypeBuilder<TreatmentType> b)
    {
        b.HasKey(k => k.Id);
        b.ComplexProperty(c => c.CoPaymentAmount, t => t.ToJson());
    }
}