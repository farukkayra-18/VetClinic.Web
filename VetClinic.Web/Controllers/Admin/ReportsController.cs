using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Web.Data;

namespace VetClinic.Web.Controllers.Admin;

[Authorize(Roles = SeedData.RoleAdmin)]
public class ReportsController : Controller
{
    public IActionResult Index() => View();
}