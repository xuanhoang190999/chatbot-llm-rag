namespace Innova.ChatbotService.Core.Models;

public class ChatModel
{
    public string Message { get; set; }
    public int? TopK { get; set; }
    public float? MinScore { get; set; }
}
