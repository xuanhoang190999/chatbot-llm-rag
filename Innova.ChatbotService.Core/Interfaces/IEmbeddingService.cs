namespace Innova.ChatbotService.Core.Interfaces;

public interface IEmbeddingService
{
    Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default);
    Task<int> GetDimAsync(CancellationToken ct = default);
    string ModelName { get; }
}