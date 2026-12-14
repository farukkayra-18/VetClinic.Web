using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;

namespace VetClinic.Web.Controllers.Admin;

[Authorize(Roles = SeedData.RoleAdmin)]
public class ReportsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Clinics = await db.Clinics.OrderBy(c => c.Name).ToListAsync();
        return View();
    }
}