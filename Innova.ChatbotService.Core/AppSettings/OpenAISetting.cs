namespace Innova.ChatbotService.Shared.AppSettings;

public class OpenAISetting
{
    public string ApiKey { get; set; } = "";
    public string EmbedModel { get; set; } = "text-embedding-3-small";
    public string ChatModel { get; set; } = "gpt-4o-mini";
    public string BaseUrl { get; set; } = "https://api.openai.com/v1";
}
