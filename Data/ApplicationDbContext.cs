using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicService> ClinicServices => Set<ClinicService>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VeterinarianAvailability> Availabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ExaminationNote> ExaminationNotes => Set<ExaminationNote>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<VeterinarianService>()
            .HasKey(x => new { x.VeterinarianId, x.ClinicServiceId });

        builder.Entity<Appointment>()
            .HasOne(x => x.ExaminationNote)
            .WithOne(x => x.Appointment)
            .HasForeignKey<ExaminationNote>(x => x.AppointmentId);

        builder.Entity<ClinicService>().Property(x => x.Price).HasPrecision(10, 2);
        builder.Entity<Appointment>().Property(x => x.Price).HasPrecision(10, 2);
        builder.Entity<Pet>().Property(x => x.WeightKg).HasPrecision(6, 2);
    }
}
