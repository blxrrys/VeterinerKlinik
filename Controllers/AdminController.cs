using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

namespace VeterinerKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Pending = await _db.Appointments.CountAsync(x => x.Status == AppointmentStatus.Bekliyor);
        ViewBag.Pets = await _db.Pets.CountAsync();
        ViewBag.Vets = await _db.Veterinarians.CountAsync();
        ViewBag.Services = await _db.ClinicServices.CountAsync();
        return View();
    }
}
