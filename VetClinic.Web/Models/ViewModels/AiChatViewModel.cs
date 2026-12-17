namespace VetClinic.Web.Models.ViewModels;

public class AiChatTurnViewModel
{
    public string Role { get; set; } = "user"; // "user" veya "model"
    public string Text { get; set; } = string.Empty;
}

public class AiChatRequestViewModel
{
    public string Message { get; set; } = string.Empty;
    public List<AiChatTurnViewModel> History { get; set; } = new();
}

public class AiChatResponseViewModel
{
    public string Reply { get; set; } = string.Empty;
    public List<string> UsedTools { get; set; } = new();
}