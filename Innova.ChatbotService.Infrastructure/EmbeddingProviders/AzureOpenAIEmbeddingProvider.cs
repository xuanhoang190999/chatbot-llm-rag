using Innova.ChatbotService.Core.Interfaces;

namespace Innova.ChatbotService.Infrastructure.EmbeddingProviders;

public class AzureOpenAIEmbeddingProvider : IEmbeddingService
{
    public string ModelName => throw new NotImplementedException();

    public Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<int> GetDimAsync(CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}
