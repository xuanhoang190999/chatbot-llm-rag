namespace Innova.ChatbotService.Shared.AppSettings;

public class QdrantSetting
{
    public string Endpoint { get; set; } = "http://localhost:6333";
    public string Collection { get; set; } = "docs_basic";
}