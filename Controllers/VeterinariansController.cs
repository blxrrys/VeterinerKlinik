using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

public class VeterinariansController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public VeterinariansController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<IActionResult> Index()
    {
        var vets = await _db.Veterinarians
            .Include(x => x.Services).ThenInclude(x => x.ClinicService)
            .Include(x => x.Availabilities)
            .OrderBy(x => x.FullName)
            .ToListAsync();
        return View(vets);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        ViewBag.Services = await _db.ClinicServices.OrderBy(x => x.Name).ToListAsync();
        return View(new VeterinarianFormViewModel());
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        ViewBag.Services = await _db.ClinicServices.OrderBy(x => x.Name).ToListAsync();
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Şifre zorunludur.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            EmailConfirmed = true,
            ApiKey = Guid.NewGuid().ToString("N")
        };
        var created = await _users.CreateAsync(user, model.Password!);
        if (!created.Succeeded)
        {
            foreach (var error in created.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        await _users.AddToRoleAsync(user, "Veteriner");
        var vet = new Veterinarian
        {
            UserId = user.Id,
            ClinicId = await _db.Clinics.Select(x => x.Id).FirstAsync(),
            FullName = model.FullName,
            Specialty = model.Specialty
        };
        _db.Veterinarians.Add(vet);
        await _db.SaveChangesAsync();
        await SaveServicesAsync(vet.Id, model.ServiceIds);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _db.Veterinarians.Include(x => x.User).Include(x => x.Services).FirstOrDefaultAsync(x => x.Id == id);
        if (vet == null)
        {
            return NotFound();
        }

        ViewBag.Services = await _db.ClinicServices.OrderBy(x => x.Name).ToListAsync();
        return View(new VeterinarianFormViewModel
        {
            Id = vet.Id,
            FullName = vet.FullName,
            Email = vet.User?.Email ?? "",
            Specialty = vet.Specialty,
            ServiceIds = vet.Services.Select(x => x.ClinicServiceId).ToList()
        });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel model)
    {
        ViewBag.Services = await _db.ClinicServices.OrderBy(x => x.Name).ToListAsync();
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var vet = await _db.Veterinarians.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
        if (vet == null)
        {
            return NotFound();
        }

        vet.FullName = model.FullName;
        vet.Specialty = model.Specialty;
        if (vet.User != null)
        {
            vet.User.FullName = model.FullName;
            vet.User.Email = model.Email;
            vet.User.UserName = model.Email;
            await _users.UpdateAsync(vet.User);
            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                var token = await _users.GeneratePasswordResetTokenAsync(vet.User);
                await _users.ResetPasswordAsync(vet.User, token, model.Password);
            }
        }

        await _db.SaveChangesAsync();
        await SaveServicesAsync(vet.Id, model.ServiceIds);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _db.Veterinarians.FindAsync(id);
        if (vet == null)
        {
            return NotFound();
        }

        if (await _db.Appointments.AnyAsync(x => x.VeterinarianId == id))
        {
            TempData["Hata"] = "Randevusu olan hekim silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var links = _db.VeterinarianServices.Where(x => x.VeterinarianId == id);
        var hours = _db.Availabilities.Where(x => x.VeterinarianId == id);
        _db.VeterinarianServices.RemoveRange(links);
        _db.Availabilities.RemoveRange(hours);
        _db.Veterinarians.Remove(vet);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Availability(int id)
    {
        var vet = await _db.Veterinarians.Include(x => x.Availabilities).FirstOrDefaultAsync(x => x.Id == id);
        if (vet == null || !CanManage(vet))
        {
            return Forbid();
        }

        return View(vet);
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(int veterinarianId, DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime)
    {
        var vet = await _db.Veterinarians.FindAsync(veterinarianId);
        if (vet == null || !CanManage(vet))
        {
            return Forbid();
        }

        if (endTime <= startTime)
        {
            TempData["Hata"] = "Bitiş saati başlangıçtan sonra olmalıdır.";
            return RedirectToAction(nameof(Availability), new { id = veterinarianId });
        }

        _db.Availabilities.Add(new VeterinarianAvailability
        {
            VeterinarianId = veterinarianId,
            DayOfWeek = dayOfWeek,
            StartTime = startTime,
            EndTime = endTime
        });
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Availability), new { id = veterinarianId });
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int id)
    {
        var item = await _db.Availabilities.Include(x => x.Veterinarian).FirstOrDefaultAsync(x => x.Id == id);
        if (item?.Veterinarian == null || !CanManage(item.Veterinarian))
        {
            return Forbid();
        }

        _db.Availabilities.Remove(item);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Availability), new { id = item.VeterinarianId });
    }

    private bool CanManage(Veterinarian vet)
    {
        if (User.IsInRole("Admin"))
        {
            return true;
        }

        var userId = _users.GetUserId(User);
        return vet.UserId == userId;
    }

    private async Task SaveServicesAsync(int veterinarianId, List<int> serviceIds)
    {
        var existing = _db.VeterinarianServices.Where(x => x.VeterinarianId == veterinarianId);
        _db.VeterinarianServices.RemoveRange(existing);
        foreach (var serviceId in serviceIds.Distinct())
        {
            _db.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = veterinarianId,
                ClinicServiceId = serviceId
            });
        }
        await _db.SaveChangesAsync();
    }
}
