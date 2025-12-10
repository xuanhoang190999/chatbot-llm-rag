using Innova.ChatbotService.Core.Interfaces;

namespace Innova.ChatbotService.Infrastructure.EmbeddingProviders;

public class OllamaEmbeddingProvider : IEmbeddingService
{
    public string ModelName => throw new NotImplementedException();

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public async Task<int> GetDimAsync(CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}
