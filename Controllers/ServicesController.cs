using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

public class ServicesController : Controller
{
    private readonly ApplicationDbContext _db;

    public ServicesController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _db.ClinicServices.OrderBy(x => x.Name).ToListAsync());
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create() => View(new ClinicService { DurationMinutes = 30 });

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicService model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.ClinicId = await _db.Clinics.Select(x => x.Id).FirstAsync();
        _db.ClinicServices.Add(model);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _db.ClinicServices.FindAsync(id);
        return service == null ? NotFound() : View(service);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicService model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var service = await _db.ClinicServices.FindAsync(id);
        if (service == null)
        {
            return NotFound();
        }

        service.Name = model.Name;
        service.Description = model.Description;
        service.DurationMinutes = model.DurationMinutes;
        service.Price = model.Price;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _db.ClinicServices.FindAsync(id);
        if (service == null)
        {
            return NotFound();
        }

        var used = await _db.Appointments.AnyAsync(x => x.ClinicServiceId == id)
            || await _db.VeterinarianServices.AnyAsync(x => x.ClinicServiceId == id);
        if (used)
        {
            TempData["Hata"] = "Bu hizmet hekimlere veya randevulara bağlı olduğu için silinemedi.";
            return RedirectToAction(nameof(Index));
        }

        _db.ClinicServices.Remove(service);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
