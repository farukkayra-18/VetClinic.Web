using Microsoft.AspNetCore.Identity;

namespace VetClinic.Web.Models.Entities;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string? McpApiKeyHash { get; set; }

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
}