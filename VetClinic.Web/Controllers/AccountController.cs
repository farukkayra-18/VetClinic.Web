using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Web.Data;
using VetClinic.Web.Models.Entities;
using VetClinic.Web.Models.ViewModels;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using VetClinic.Web.Mcp;

namespace VetClinic.Web.Controllers;

public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : Controller
{
    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var yeniUye = new ApplicationUser
        {
            UserName = vm.Email,
            Email = vm.Email,
            FullName = vm.FullName,
            EmailConfirmed = true
        };

        var sonuc = await userManager.CreateAsync(yeniUye, vm.Password);
        if (!sonuc.Succeeded)
        {
            foreach (var err in sonuc.Errors)
                ModelState.AddModelError(string.Empty, err.Description);
            return View(vm);
        }

        await userManager.AddToRoleAsync(yeniUye, SeedData.RoleMember);
        await signInManager.SignInAsync(yeniUye, isPersistent: false);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm, string? returnUrl = null)
    {
        if (!ModelState.IsValid) return View(vm);

        var giris = await signInManager.PasswordSignInAsync(
            vm.Email, vm.Password, vm.RememberMe, lockoutOnFailure: false);

        if (giris.Succeeded)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> McpKey()
    {
        var user = await userManager.GetUserAsync(User);
        ViewBag.HasKey = !string.IsNullOrEmpty(user?.McpApiKeyHash);
        return View();
    }

    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateMcpKey()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var rawKey = "vet_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        user.McpApiKeyHash = McpAuthHandler.HashKey(rawKey);
        await userManager.UpdateAsync(user);

        TempData["NewMcpKey"] = rawKey;
        TempData["Success"] = "Yeni MCP anahtarınız oluşturuldu. Güvenlik gereği yalnızca bu ekranda bir kez gösterilir.";
        return RedirectToAction(nameof(McpKey));
    }
}