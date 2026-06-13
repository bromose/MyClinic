using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyClinic.Domain.Entities;

namespace MyClinic.Infrastructure.Configurations;

public class ConsultationConfiguration : IEntityTypeConfiguration<Consultation>
{
    public void Configure(EntityTypeBuilder<Consultation> b)
    {
        b.HasKey(k => k.Id);
        b.ComplexProperty(k => k.Time, t => t.ToJson());
        b.ComplexProperty(c => c.CoPaymentAmount, t => t.ToJson());
        b.Property(k => k.Status).HasConversion<string>();
    }
}