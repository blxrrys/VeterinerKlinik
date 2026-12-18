using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

namespace VeterinerKlinik.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly KlinikIslemleri _islemler;

    public AppointmentsController(ApplicationDbContext db, UserManager<ApplicationUser> users, KlinikIslemleri islemler)
    {
        _db = db;
        _users = users;
        _islemler = islemler;
    }

    public async Task<IActionResult> Index()
    {
        var query = _db.Appointments
            .Include(x => x.Pet)
            .Include(x => x.ClinicService)
            .Include(x => x.Veterinarian)
            .Include(x => x.ExaminationNote)
            .AsQueryable();

        if (User.IsInRole("Uye") && !User.IsInRole("Admin"))
        {
            var userId = _users.GetUserId(User);
            query = query.Where(x => x.Pet!.OwnerId == userId);
        }
        else if (User.IsInRole("Veteriner") && !User.IsInRole("Admin"))
        {
            var userId = _users.GetUserId(User);
            query = query.Where(x => x.Veterinarian!.UserId == userId);
        }

        return View(await query.OrderByDescending(x => x.StartAt).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var appointment = await LoadAsync(id);
        if (appointment == null || !CanSee(appointment))
        {
            return NotFound();
        }

        return View(appointment);
    }

    [Authorize(Roles = "Uye")]
    public async Task<IActionResult> Create()
    {
        await FillListsAsync();
        return View(new AppointmentFormViewModel { StartAt = DateTime.Today.AddDays(1).AddHours(10) });
    }

    [Authorize(Roles = "Uye")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        await FillListsAsync();
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _islemler.CreateAppointmentAsync(
            _users.GetUserId(User)!,
            model.PetId,
            model.ClinicServiceId,
            model.VeterinarianId,
            model.StartAt);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var appointment = await LoadAsync(id);
        if (appointment == null || !CanManage(appointment))
        {
            return NotFound();
        }

        appointment.Status = AppointmentStatus.Onaylandi;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var appointment = await LoadAsync(id);
        if (appointment == null || !CanManage(appointment))
        {
            return NotFound();
        }

        appointment.Status = AppointmentStatus.Reddedildi;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string note)
    {
        var appointment = await LoadAsync(id);
        if (appointment == null || !CanManage(appointment))
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(note))
        {
            TempData["Hata"] = "Muayene notu zorunludur.";
            return RedirectToAction(nameof(Details), new { id });
        }

        appointment.Status = AppointmentStatus.Tamamlandi;
        if (appointment.ExaminationNote == null)
        {
            _db.ExaminationNotes.Add(new ExaminationNote
            {
                AppointmentId = appointment.Id,
                VeterinarianId = appointment.VeterinarianId,
                Note = note.Trim(),
                CreatedAt = DateTime.Now
            });
        }
        else
        {
            appointment.ExaminationNote.Note = note.Trim();
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var appointment = await _db.Appointments.Include(x => x.ExaminationNote).FirstOrDefaultAsync(x => x.Id == id);
        if (appointment == null)
        {
            return NotFound();
        }

        if (appointment.ExaminationNote != null)
        {
            _db.ExaminationNotes.Remove(appointment.ExaminationNote);
        }

        _db.Appointments.Remove(appointment);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<Appointment?> LoadAsync(int id)
    {
        return await _db.Appointments
            .Include(x => x.Pet)
            .Include(x => x.ClinicService)
            .Include(x => x.Veterinarian)
            .Include(x => x.ExaminationNote)
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    private bool CanSee(Appointment appointment)
    {
        if (User.IsInRole("Admin"))
        {
            return true;
        }

        var userId = _users.GetUserId(User);
        if (User.IsInRole("Veteriner"))
        {
            return appointment.Veterinarian?.UserId == userId;
        }

        return appointment.Pet?.OwnerId == userId;
    }

    private bool CanManage(Appointment appointment)
    {
        if (User.IsInRole("Admin"))
        {
            return true;
        }

        return User.IsInRole("Veteriner") && appointment.Veterinarian?.UserId == _users.GetUserId(User);
    }

    private async Task FillListsAsync()
    {
        var userId = _users.GetUserId(User);
        ViewBag.Pets = await _db.Pets.Where(x => x.OwnerId == userId).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Services = await _db.ClinicServices.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Veterinarians = await _db.Veterinarians.OrderBy(x => x.FullName).ToListAsync();
    }
}
