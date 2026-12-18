using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

[Authorize]
public class PetsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IWebHostEnvironment _env;

    public PetsController(ApplicationDbContext db, UserManager<ApplicationUser> users, IWebHostEnvironment env)
    {
        _db = db;
        _users = users;
        _env = env;
    }

    public async Task<IActionResult> Index()
    {
        var query = _db.Pets.Include(x => x.Owner).AsQueryable();
        if (!User.IsInRole("Admin"))
        {
            var userId = _users.GetUserId(User);
            query = query.Where(x => x.OwnerId == userId);
        }

        return View(await query.OrderBy(x => x.Name).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await _db.Pets.Include(x => x.Vaccinations).FirstOrDefaultAsync(x => x.Id == id);
        if (pet == null || !CanSee(pet))
        {
            return NotFound();
        }

        return View(pet);
    }

    [Authorize(Roles = "Uye,Admin")]
    public IActionResult Create() => View(new Pet { BirthDate = DateOnly.FromDateTime(DateTime.Today.AddYears(-1)) });

    [Authorize(Roles = "Uye,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Pet model, IFormFile? photo)
    {
        ModelState.Remove(nameof(model.OwnerId));
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.OwnerId = _users.GetUserId(User)!;
        model.PhotoPath = await SavePhotoAsync(photo);
        _db.Pets.Add(model);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _db.Pets.FindAsync(id);
        if (pet == null || !CanSee(pet))
        {
            return NotFound();
        }

        return View(pet);
    }

    [Authorize(Roles = "Uye,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Pet model, IFormFile? photo)
    {
        var pet = await _db.Pets.FindAsync(id);
        if (pet == null || !CanSee(pet))
        {
            return NotFound();
        }

        ModelState.Remove(nameof(model.OwnerId));
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        pet.Name = model.Name;
        pet.Species = model.Species;
        pet.Breed = model.Breed;
        pet.BirthDate = model.BirthDate;
        pet.WeightKg = model.WeightKg;
        var saved = await SavePhotoAsync(photo);
        if (saved != null)
        {
            pet.PhotoPath = saved;
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Uye,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _db.Pets.FindAsync(id);
        if (pet == null || !CanSee(pet))
        {
            return NotFound();
        }

        if (await _db.Appointments.AnyAsync(x => x.PetId == id))
        {
            TempData["Hata"] = "Randevusu olan hayvan silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var vaccines = _db.VaccinationRecords.Where(x => x.PetId == id);
        _db.VaccinationRecords.RemoveRange(vaccines);
        _db.Pets.Remove(pet);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool CanSee(Pet pet)
    {
        return User.IsInRole("Admin") || pet.OwnerId == _users.GetUserId(User);
    }

    private async Task<string?> SavePhotoAsync(IFormFile? photo)
    {
        if (photo == null || photo.Length == 0)
        {
            return null;
        }

        var ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
        if (ext is not ".jpg" and not ".jpeg" and not ".png" and not ".webp")
        {
            return null;
        }

        var folder = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(folder);
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var path = Path.Combine(folder, fileName);
        await using var stream = System.IO.File.Create(path);
        await photo.CopyToAsync(stream);
        return "/uploads/" + fileName;
    }
}
