using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetClinic.Web.Data;

namespace VetClinic.Web.Mcp;

public class McpAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    ApplicationDbContext db) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "McpApiKey";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? rawKey = null;

        if (Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            var value = authHeader.ToString();
            if (value.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                rawKey = value["Bearer ".Length..].Trim();
        }

        if (string.IsNullOrWhiteSpace(rawKey) && Request.Headers.TryGetValue("X-Api-Key", out var apiKeyHeader))
        {
            rawKey = apiKeyHeader.ToString().Trim();
        }

        if (string.IsNullOrWhiteSpace(rawKey))
            return AuthenticateResult.NoResult();

        var keyHash = HashKey(rawKey);
        var user = await db.Users.FirstOrDefaultAsync(u => u.McpApiKeyHash == keyHash);
        if (user is null)
            return AuthenticateResult.Fail("Geçersiz MCP anahtarı.");

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.Email ?? user.UserName ?? user.Id)
        };

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);
        return AuthenticateResult.Success(ticket);
    }

    public static string HashKey(string rawKey)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawKey));
        return Convert.ToHexString(bytes);
    }
}