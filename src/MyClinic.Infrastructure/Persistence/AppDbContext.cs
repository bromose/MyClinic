using Microsoft.EntityFrameworkCore;
using MyClinic.Domain.Entities;

namespace MyClinic.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public DbSet<Consultation> Consultations => Set<Consultation>();
    public DbSet<TreatmentType> TreatmentTypes => Set<TreatmentType>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Practitioner> Practitioners => Set<Practitioner>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
     }
}
