namespace Innova.ChatbotService.Core.Models.Qdrants;

public class QdrantSearchResponse
{
    public List<QdrantHit> Result { get; set; }
}

public class QdrantHit
{
    public string Id { get; set; }
    public float Score { get; set; }
    public QdrantPayload Payload { get; set; }
}

public class QdrantPayload
{
    public string Text { get; set; }
    public string Source { get; set; }
}