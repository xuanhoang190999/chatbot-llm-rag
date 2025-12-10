using Innova.ChatbotService.Core.Models.Vectors;

namespace Innova.ChatbotService.Core.Interfaces;

public interface IQdrantClient
{
    Task EnsureCollectionAsync(int vectorSize, CancellationToken ct = default);
    Task UpsertAsync(IEnumerable<VecPoint> points, CancellationToken ct = default);
    Task<List<VecHit>> SearchAsync(float[] query, int topK, CancellationToken ct = default);
}