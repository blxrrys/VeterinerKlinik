using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

[ApiController]
[Route("api/veterinarians")]
public class VeterinariansApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly KlinikIslemleri _islemler;

    public VeterinariansApiController(ApplicationDbContext db, KlinikIslemleri islemler)
    {
        _db = db;
        _islemler = islemler;
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var data = await _db.Veterinarians
            .OrderBy(x => x.FullName)
            .Select(x => new
            {
                x.Id,
                x.FullName,
                x.Specialty,
                Hizmetler = x.Services.Select(s => s.ClinicService!.Name)
            })
            .ToListAsync();

        return Ok(data);
    }

    [HttpGet("available")]
    public async Task<IActionResult> Available(int serviceId, DateOnly date)
    {
        if (serviceId <= 0)
        {
            return BadRequest(new { message = "serviceId zorunludur." });
        }

        if (!await _db.ClinicServices.AnyAsync(x => x.Id == serviceId))
        {
            return NotFound(new { message = "Hizmet bulunamadı." });
        }

        var slots = await _islemler.GetAvailableSlotsAsync(serviceId, date);
        var vets = slots
            .GroupBy(x => new { x.VeterinarianId, x.VeterinarianName })
            .Select(g => new
            {
                g.Key.VeterinarianId,
                g.Key.VeterinarianName,
                Saatler = g.Select(x => x.StartAt)
            });

        return Ok(vets);
    }
}

[ApiController]
[Route("api/pets")]
[Authorize(AuthenticationSchemes = "Identity.Application,ApiKey")]
public class PetsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly KlinikIslemleri _islemler;

    public PetsApiController(ApplicationDbContext db, UserManager<ApplicationUser> users, KlinikIslemleri islemler)
    {
        _db = db;
        _users = users;
        _islemler = islemler;
    }

    [HttpGet("{id:int}/vaccinations")]
    public async Task<IActionResult> Vaccinations(int id)
    {
        var pet = await _db.Pets.FirstOrDefaultAsync(x => x.Id == id);
        if (pet == null)
        {
            return NotFound(new { message = "Hayvan bulunamadı." });
        }

        var userId = _users.GetUserId(User);
        if (!User.IsInRole("Admin") && pet.OwnerId != userId)
        {
            if (!User.IsInRole("Veteriner"))
            {
                return NotFound(new { message = "Hayvan bulunamadı." });
            }

            var vet = await _db.Veterinarians.FirstOrDefaultAsync(x => x.UserId == userId);
            var allowed = vet != null && await _db.Appointments.AnyAsync(x => x.PetId == id && x.VeterinarianId == vet.Id);
            if (!allowed)
            {
                return NotFound(new { message = "Hayvan bulunamadı." });
            }
        }

        var result = await _islemler.GetVaccinationCalendarAsync(
            userId ?? "",
            User.IsInRole("Admin"),
            User.IsInRole("Veteriner"),
            (await _db.Veterinarians.FirstOrDefaultAsync(x => x.UserId == userId))?.Id,
            pet.Name);

        return Ok(result);
    }
}

[ApiController]
[Route("api/reports")]
[Authorize(Roles = "Admin", AuthenticationSchemes = "Identity.Application,ApiKey")]
public class ReportsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ReportsApiController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("services")]
    public async Task<IActionResult> Services()
    {
        var data = await _db.Appointments
            .Where(x => x.Status == AppointmentStatus.Onaylandi || x.Status == AppointmentStatus.Tamamlandi)
            .GroupBy(x => x.ClinicService!.Name)
            .Select(g => new
            {
                Hizmet = g.Key,
                RandevuSayisi = g.Count(),
                Ciro = g.Sum(x => x.Price)
            })
            .OrderBy(x => x.Hizmet)
            .ToListAsync();

        return Ok(data);
    }
}

[ApiController]
[Route("api/appointments")]
[Authorize(AuthenticationSchemes = "Identity.Application,ApiKey")]
public class AppointmentsApiController : ControllerBase
{
    private readonly KlinikIslemleri _islemler;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ApplicationDbContext _db;

    public AppointmentsApiController(KlinikIslemleri islemler, UserManager<ApplicationUser> users, ApplicationDbContext db)
    {
        _islemler = islemler;
        _users = users;
        _db = db;
    }

    [HttpPost]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var userId = _users.GetUserId(User);
        if (userId == null)
        {
            return Unauthorized();
        }

        var pet = await _db.Pets.FirstOrDefaultAsync(x => x.Id == model.PetId);
        if (pet == null)
        {
            return NotFound(new { message = "Hayvan bulunamadı." });
        }

        if (!User.IsInRole("Admin") && pet.OwnerId != userId)
        {
            return NotFound(new { message = "Hayvan bulunamadı." });
        }

        var ownerId = pet.OwnerId;
        var result = await _islemler.CreateAppointmentAsync(ownerId, model.PetId, model.ClinicServiceId, model.VeterinarianId, model.StartAt);
        if (!result.Success)
        {
            return BadRequest(new { message = result.Message });
        }

        return Created($"/api/appointments/{result.Id}", new { id = result.Id, message = result.Message, status = "Bekliyor" });
    }
}
