namespace Innova.ChatbotService.Shared.AppSettings;

public class AppSetting
{
    public string Provider { get; set; } = "OpenAI";
    public OpenAISetting OpenAI { get; set; } = new();
    public QdrantSetting Qdrant { get; set; } = new();
    public RagSetting Rag { get; set; } = new();
}
