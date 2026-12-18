using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var config = services.GetRequiredService<IConfiguration>();

        foreach (var role in new[] { "Admin", "Veteriner", "Uye" })
        {
            if (!await roles.RoleExistsAsync(role))
            {
                await roles.CreateAsync(new IdentityRole(role));
            }
        }

        var adminEmail = config["Seed:AdminEmail"] ?? "B211210571@sakarya.edu.tr";
        var adminPassword = config["Seed:AdminPassword"] ?? "sau";

        var oldAdmin = await users.FindByEmailAsync("ogrencinumarasi@sakarya.edu.tr");
        if (oldAdmin != null && !string.Equals(oldAdmin.Email, adminEmail, StringComparison.OrdinalIgnoreCase))
        {
            await users.SetEmailAsync(oldAdmin, adminEmail);
            await users.SetUserNameAsync(oldAdmin, adminEmail);
        }

        await EnsureUserAsync(users, adminEmail, adminPassword, "Klinik Yöneticisi", "Admin");
        var vetUser = await EnsureUserAsync(users, "veteriner@sakarya.edu.tr", "sau", "Ayşe Demir", "Veteriner");
        var vetUser2 = await EnsureUserAsync(users, "veteriner2@sakarya.edu.tr", "sau", "Mehmet Kaya", "Veteriner");
        var member = await EnsureUserAsync(users, "uye@sakarya.edu.tr", "sau", "Elif Yılmaz", "Uye");

        if (!await db.Clinics.AnyAsync())
        {
            db.Clinics.Add(new Clinic
            {
                Name = "Pati Veteriner Kliniği",
                Address = "Sakarya",
                Phone = "0264 000 00 00",
                OpenTime = new TimeOnly(9, 0),
                CloseTime = new TimeOnly(17, 0),
                WorkingDays = "Pazartesi-Cuma"
            });
            await db.SaveChangesAsync();
        }

        var clinic = await db.Clinics.FirstAsync();

        if (!await db.ClinicServices.AnyAsync())
        {
            db.ClinicServices.AddRange(
                new ClinicService { ClinicId = clinic.Id, Name = "Muayene", Description = "Genel muayene", DurationMinutes = 30, Price = 500 },
                new ClinicService { ClinicId = clinic.Id, Name = "Aşı", Description = "Aşı uygulaması", DurationMinutes = 20, Price = 350 },
                new ClinicService { ClinicId = clinic.Id, Name = "Kısırlaştırma", Description = "Cerrahi kısırlaştırma", DurationMinutes = 90, Price = 2500 },
                new ClinicService { ClinicId = clinic.Id, Name = "Diş temizliği", Description = "Diş bakımı", DurationMinutes = 45, Price = 800 },
                new ClinicService { ClinicId = clinic.Id, Name = "Tıraş ve bakım", Description = "Tüy bakımı", DurationMinutes = 40, Price = 400 }
            );
            await db.SaveChangesAsync();
        }

        var servicesList = await db.ClinicServices.ToListAsync();

        if (!await db.Veterinarians.AnyAsync())
        {
            var vet1 = new Veterinarian
            {
                UserId = vetUser.Id,
                ClinicId = clinic.Id,
                FullName = "Ayşe Demir",
                Specialty = "Küçük hayvan"
            };
            var vet2 = new Veterinarian
            {
                UserId = vetUser2.Id,
                ClinicId = clinic.Id,
                FullName = "Mehmet Kaya",
                Specialty = "Cerrahi"
            };
            db.Veterinarians.AddRange(vet1, vet2);
            await db.SaveChangesAsync();

            foreach (var service in servicesList)
            {
                db.VeterinarianServices.Add(new VeterinarianService { VeterinarianId = vet1.Id, ClinicServiceId = service.Id });
                if (service.Name is "Muayene" or "Kısırlaştırma")
                {
                    db.VeterinarianServices.Add(new VeterinarianService { VeterinarianId = vet2.Id, ClinicServiceId = service.Id });
                }
            }

            foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                db.Availabilities.Add(new VeterinarianAvailability { VeterinarianId = vet1.Id, DayOfWeek = day, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(17, 0) });
                db.Availabilities.Add(new VeterinarianAvailability { VeterinarianId = vet2.Id, DayOfWeek = day, StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(16, 0) });
            }

            await db.SaveChangesAsync();
        }

        if (!await db.Pets.AnyAsync())
        {
            var pet = new Pet
            {
                OwnerId = member.Id,
                Name = "Pamuk",
                Species = "Kedi",
                Breed = "Tekir",
                BirthDate = new DateOnly(2022, 4, 10),
                WeightKg = 4.2m
            };
            db.Pets.Add(pet);
            await db.SaveChangesAsync();

            db.VaccinationRecords.Add(new VaccinationRecord
            {
                PetId = pet.Id,
                VaccineName = "Karma aşı",
                AppliedDate = new DateOnly(2026, 6, 1),
                NextDoseDate = new DateOnly(2027, 6, 1)
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> users,
        string email,
        string password,
        string fullName,
        string role)
    {
        var user = await users.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                ApiKey = Guid.NewGuid().ToString("N")
            };
            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(string.Join(" ", result.Errors.Select(x => x.Description)));
            }
        }

        if (string.IsNullOrWhiteSpace(user.ApiKey))
        {
            user.ApiKey = Guid.NewGuid().ToString("N");
            await users.UpdateAsync(user);
        }

        if (!await users.IsInRoleAsync(user, role))
        {
            await users.AddToRoleAsync(user, role);
        }

        return user;
    }
}
