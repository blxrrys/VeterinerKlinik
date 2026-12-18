using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

[Authorize]
public class VaccinationsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public VaccinationsController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<IActionResult> Index()
    {
        var query = _db.VaccinationRecords.Include(x => x.Pet).AsQueryable();
        if (User.IsInRole("Uye") && !User.IsInRole("Admin"))
        {
            var userId = _users.GetUserId(User);
            query = query.Where(x => x.Pet!.OwnerId == userId);
        }

        return View(await query.OrderByDescending(x => x.AppliedDate).ToListAsync());
    }

    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Create()
    {
        ViewBag.Pets = await _db.Pets.OrderBy(x => x.Name).ToListAsync();
        return View(new VaccinationRecord { AppliedDate = DateOnly.FromDateTime(DateTime.Today) });
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationRecord model)
    {
        ViewBag.Pets = await _db.Pets.OrderBy(x => x.Name).ToListAsync();
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!await _db.Pets.AnyAsync(x => x.Id == model.PetId))
        {
            ModelState.AddModelError(nameof(model.PetId), "Hayvan bulunamadı.");
            return View(model);
        }

        _db.VaccinationRecords.Add(model);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Edit(int id)
    {
        var record = await _db.VaccinationRecords.FindAsync(id);
        if (record == null)
        {
            return NotFound();
        }

        ViewBag.Pets = await _db.Pets.OrderBy(x => x.Name).ToListAsync();
        return View(record);
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationRecord model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        ViewBag.Pets = await _db.Pets.OrderBy(x => x.Name).ToListAsync();
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var record = await _db.VaccinationRecords.FindAsync(id);
        if (record == null)
        {
            return NotFound();
        }

        record.PetId = model.PetId;
        record.VaccineName = model.VaccineName;
        record.AppliedDate = model.AppliedDate;
        record.NextDoseDate = model.NextDoseDate;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Veteriner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var record = await _db.VaccinationRecords.FindAsync(id);
        if (record == null)
        {
            return NotFound();
        }

        _db.VaccinationRecords.Remove(record);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
