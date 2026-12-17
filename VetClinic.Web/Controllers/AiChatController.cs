using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Web.Models.ViewModels;
using VetClinic.Web.Services.Interfaces;

namespace VetClinic.Web.Controllers;

[Authorize]
public class AiChatController : Controller
{
    private readonly IAiChatService _aiChatService;

    public AiChatController(IAiChatService aiChatService)
    {
        _aiChatService = aiChatService;
    }

    [HttpGet]
    public IActionResult Index() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Send([FromBody] AiChatRequestViewModel request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            return BadRequest(new { error = "Mesaj boş olamaz." });

        try
        {
            // HTTP üzerinden kendi /mcp ucuna bağlan (dev sertifika sorununa takılmamak için)
            var mcpEndpoint = Request.IsHttps
                ? "http://localhost:5013/mcp"
                : $"{Request.Scheme}://{Request.Host}/mcp";

            var cookieHeader = Request.Headers.Cookie.ToString();
            var response = await _aiChatService.SendMessageAsync(request, mcpEndpoint, cookieHeader, ct);
            return Ok(response);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }
}