using Microsoft.AspNetCore.Identity;
using VetClinic.Web.Models.Entities;

namespace VetClinic.Web.Data;

public static class SeedData
{
    public const string RoleAdmin = "Admin";
    public const string RoleVet = "Veterinarian";
    public const string RoleMember = "Member";

    public static async Task EnsureSeededAsync(IServiceProvider appServices)
    {
        using var scope = appServices.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var r in new[] { RoleAdmin, RoleVet, RoleMember })
        {
            if (!await roles.RoleExistsAsync(r))
                await roles.CreateAsync(new IdentityRole(r));
        }

        const string adminMail = "b241210039@sakarya.edu.tr";
        const string adminPass = "sau";

        if (await users.FindByEmailAsync(adminMail) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminMail,
                Email = adminMail,
                FullName = "Klinik Yöneticisi",
                EmailConfirmed = true
            };

            var created = await users.CreateAsync(admin, adminPass);
            if (created.Succeeded)
                await users.AddToRoleAsync(admin, RoleAdmin);
        }
    }
}