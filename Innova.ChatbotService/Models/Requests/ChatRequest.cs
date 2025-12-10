namespace Innova.ChatbotService.WebApi.Models.Requests
{
    public class ChatRequest
    {
        public string Message { get; set; }
        public int? TopK { get; set; }
        public float? MinScore { get; set; }
    }
}
