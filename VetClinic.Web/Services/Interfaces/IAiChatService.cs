using VetClinic.Web.Models.ViewModels;

namespace VetClinic.Web.Services.Interfaces;

public interface IAiChatService
{
    Task<AiChatResponseViewModel> SendMessageAsync(
        AiChatRequestViewModel request,
        string mcpEndpoint,
        string? authCookieHeader,
        CancellationToken ct = default);
}