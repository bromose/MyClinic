using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MyClinic.Domain.Entities;
using MyClinic.Domain.ValueObjects;
using MyClinic.Infrastructure.Persistence;

namespace MyClinic.Infrastructure;

/// <summary>
///     Seed-data to test og demonstration.
/// </summary>
public class SeedData
{
    public void Initialize(AppDbContext db)
    {
        var connectionString = db.Database.GetConnectionString();
        if (connectionString.IsNullOrEmpty()) throw new Exception("Connectionstring in AppDbContext is not set");
        
        if (connectionString?.Contains("memory") is true)
            db.Database.EnsureCreated();

        if (db.TreatmentTypes.Any()) return;

        var examination = new TreatmentType("Examination");
        var vaccination = new TreatmentType("Vaccination");
        var kontrol = new TreatmentType("Check-up");

        db.TreatmentTypes!.AddRange(examination, vaccination, kontrol);

        var patient1 = new Patient("Jens Hansen", "010190-1234");
        var patient2 = new Patient("Maria Nielsen", "150285-5678");

        db.Patients!.AddRange(patient1, patient2);

        var practitioner1 = new Practitioner("Dr. Pia Jensen", "Almen medicin");
        var practitioner2 = new Practitioner("Dr. Lars Pedersen", "Orthopedics");

        db.Practitioners!.AddRange(practitioner1, practitioner2);

        db.SaveChanges();
    }
}