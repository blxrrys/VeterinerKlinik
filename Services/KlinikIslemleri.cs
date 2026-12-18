using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Services;

// Randevu, müsaitlik ve aşı kuralları burada durur.
// MVC sayfaları, REST API ve MCP araçları aynı kuralları kullanır.
public class KlinikIslemleri
{
    private readonly ApplicationDbContext _db;

    public KlinikIslemleri(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<SlotDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date)
    {
        var service = await _db.ClinicServices.Include(x => x.Clinic).FirstOrDefaultAsync(x => x.Id == serviceId);
        if (service?.Clinic == null)
        {
            return new List<SlotDto>();
        }

        var vets = await _db.Veterinarians
            .Include(x => x.Availabilities)
            .Where(x => x.Services.Any(s => s.ClinicServiceId == serviceId))
            .ToListAsync();

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var busy = await _db.Appointments
            .Where(x => x.StartAt >= dayStart && x.StartAt < dayEnd)
            .Where(x => x.Status == AppointmentStatus.Bekliyor || x.Status == AppointmentStatus.Onaylandi)
            .ToListAsync();

        var slots = new List<SlotDto>();
        foreach (var vet in vets)
        {
            var availability = vet.Availabilities.FirstOrDefault(x => x.DayOfWeek == date.DayOfWeek);
            if (availability == null)
            {
                continue;
            }

            var start = Max(availability.StartTime, service.Clinic.OpenTime);
            var end = Min(availability.EndTime, service.Clinic.CloseTime);
            var cursor = date.ToDateTime(start);
            var windowEnd = date.ToDateTime(end);

            while (cursor.AddMinutes(service.DurationMinutes) <= windowEnd)
            {
                var slotEnd = cursor.AddMinutes(service.DurationMinutes);
                var overlaps = busy.Any(x =>
                    x.VeterinarianId == vet.Id &&
                    cursor < x.EndAt &&
                    x.StartAt < slotEnd);

                if (!overlaps && cursor > DateTime.Now)
                {
                    slots.Add(new SlotDto
                    {
                        VeterinarianId = vet.Id,
                        VeterinarianName = vet.FullName,
                        StartAt = cursor,
                        EndAt = slotEnd
                    });
                }

                cursor = cursor.AddMinutes(15);
            }
        }

        return slots.OrderBy(x => x.StartAt).ThenBy(x => x.VeterinarianName).ToList();
    }

    public async Task<OperationResult> CreateAppointmentAsync(string ownerId, int petId, int serviceId, int veterinarianId, DateTime startAt)
    {
        var pet = await _db.Pets.FirstOrDefaultAsync(x => x.Id == petId);
        if (pet == null)
        {
            return OperationResult.Fail("Evcil hayvan bulunamadı.");
        }

        if (pet.OwnerId != ownerId)
        {
            return OperationResult.Fail("Bu evcil hayvan size ait değil.");
        }

        var service = await _db.ClinicServices.Include(x => x.Clinic).FirstOrDefaultAsync(x => x.Id == serviceId);
        if (service?.Clinic == null)
        {
            return OperationResult.Fail("Hizmet bulunamadı.");
        }

        var vet = await _db.Veterinarians
            .Include(x => x.Availabilities)
            .Include(x => x.Services)
            .FirstOrDefaultAsync(x => x.Id == veterinarianId);
        if (vet == null)
        {
            return OperationResult.Fail("Veteriner hekim bulunamadı.");
        }

        if (!vet.Services.Any(x => x.ClinicServiceId == serviceId))
        {
            return OperationResult.Fail("Seçilen hekim bu hizmeti vermiyor.");
        }

        var endAt = startAt.AddMinutes(service.DurationMinutes);
        var availability = vet.Availabilities.FirstOrDefault(x => x.DayOfWeek == startAt.DayOfWeek);
        if (availability == null)
        {
            return OperationResult.Fail("Hekim bu gün çalışmıyor.");
        }

        var workStart = startAt.Date.Add(Max(availability.StartTime, service.Clinic.OpenTime).ToTimeSpan());
        var workEnd = startAt.Date.Add(Min(availability.EndTime, service.Clinic.CloseTime).ToTimeSpan());
        if (startAt < workStart || endAt > workEnd)
        {
            return OperationResult.Fail("Seçilen saat hekimin veya kliniğin çalışma saatleri dışında.");
        }

        if (startAt <= DateTime.Now)
        {
            return OperationResult.Fail("Geçmiş bir saate randevu alınamaz.");
        }

        var conflict = await _db.Appointments.AnyAsync(x =>
            x.VeterinarianId == veterinarianId &&
            (x.Status == AppointmentStatus.Bekliyor || x.Status == AppointmentStatus.Onaylandi) &&
            startAt < x.EndAt &&
            x.StartAt < endAt);

        if (conflict)
        {
            return OperationResult.Fail("Bu saat dolu. Hizmet süresi önceki randevuyla çakışıyor.");
        }

        var appointment = new Appointment
        {
            PetId = petId,
            ClinicServiceId = serviceId,
            VeterinarianId = veterinarianId,
            StartAt = startAt,
            EndAt = endAt,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Bekliyor
        };

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();
        return OperationResult.Ok("Randevu oluşturuldu. Durum: Bekliyor.", appointment.Id);
    }

    public async Task<object?> GetVaccinationCalendarAsync(string userId, bool isAdmin, bool isVet, int? veterinarianId, string petName)
    {
        var query = _db.Pets.Include(x => x.Vaccinations).AsQueryable();

        if (isAdmin)
        {
            // Admin tüm hayvanları görebilir.
        }
        else if (isVet && veterinarianId != null)
        {
            var petIds = await _db.Appointments
                .Where(x => x.VeterinarianId == veterinarianId)
                .Select(x => x.PetId)
                .Distinct()
                .ToListAsync();
            query = query.Where(x => petIds.Contains(x.Id) || x.OwnerId == userId);
        }
        else
        {
            query = query.Where(x => x.OwnerId == userId);
        }

        var pets = await query
            .Where(x => x.Name.ToLower() == petName.Trim().ToLower())
            .ToListAsync();

        if (pets.Count == 0)
        {
            return null;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        return pets.Select(pet => new
        {
            pet.Id,
            pet.Name,
            GecmisAsilar = pet.Vaccinations
                .OrderBy(x => x.AppliedDate)
                .Select(x => new { x.VaccineName, x.AppliedDate, x.NextDoseDate }),
            YaklasanAsilar = pet.Vaccinations
                .Where(x => x.NextDoseDate != null && x.NextDoseDate >= today)
                .OrderBy(x => x.NextDoseDate)
                .Select(x => new { x.VaccineName, x.NextDoseDate })
        });
    }

    private static TimeOnly Max(TimeOnly a, TimeOnly b) => a > b ? a : b;
    private static TimeOnly Min(TimeOnly a, TimeOnly b) => a < b ? a : b;
}
