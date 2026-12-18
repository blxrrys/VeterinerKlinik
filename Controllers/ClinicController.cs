using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class ClinicController : Controller
{
    private readonly ApplicationDbContext _db;

    public ClinicController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Edit()
    {
        var clinic = await _db.Clinics.FirstAsync();
        return View(clinic);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Clinic model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.CloseTime <= model.OpenTime)
        {
            ModelState.AddModelError(nameof(model.CloseTime), "Kapanış saati açılıştan sonra olmalıdır.");
            return View(model);
        }

        var clinic = await _db.Clinics.FirstAsync();
        clinic.Name = model.Name;
        clinic.Address = model.Address;
        clinic.Phone = model.Phone;
        clinic.OpenTime = model.OpenTime;
        clinic.CloseTime = model.CloseTime;
        clinic.WorkingDays = model.WorkingDays;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Edit));
    }
}
