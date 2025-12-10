using Innova.ChatbotService.Core.Interfaces;
using OpenAI.Embeddings;

namespace Innova.ChatbotService.Infrastructure.EmbeddingProviders;

public class OpenAIEmbeddingProvider : IEmbeddingService
{
    private readonly EmbeddingClient _client;
    private int? _dim;

    public string ModelName => "dimension probe";

    public OpenAIEmbeddingProvider(EmbeddingClient client)
    {
        _client = client;
    }

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken ct = default)
    {
        var result = await _client.GenerateEmbeddingAsync(text, cancellationToken: ct);
        var vec = result.Value.ToFloats().ToArray();
        _dim ??= vec.Length;
        return vec;
    }

    public async Task<int> GetDimAsync(CancellationToken ct = default)
    {
        if (_dim.HasValue) return _dim.Value;
        _ = await GenerateEmbeddingAsync(ModelName, ct);
        return _dim!.Value;
    }
}