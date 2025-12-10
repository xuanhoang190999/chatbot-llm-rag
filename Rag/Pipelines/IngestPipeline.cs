using Innova.ChatbotService.Core.Abstracts;
using Innova.ChatbotService.Core.Interfaces;
using Innova.ChatbotService.Core.Models;
using Innova.ChatbotService.Core.Models.Vectors;

namespace Rag.Pipelines;

public class IngestPipeline : BaseService, IRagIngestPipeline
{
    private readonly IEmbeddingService _embeddingService;
    private readonly IQdrantClient _vectorClient;

    public IngestPipeline(IEmbeddingService embeddingService, IQdrantClient vectorClient)
    {
        _embeddingService = embeddingService;
        _vectorClient = vectorClient;
    }

    public async Task<ServiceResult<bool>> IngestAsync(IEnumerable<(string Text, string? Source)> chunks, CancellationToken ct = default)
    {
        int dim = await _embeddingService.GetDimAsync(ct);
        await _vectorClient.EnsureCollectionAsync(dim, ct);

        var list = new List<VecPoint>();
        foreach (var (text, source) in chunks)
        {
            var vec = await _embeddingService.GenerateEmbeddingAsync(text, ct);
            list.Add(new VecPoint(Guid.NewGuid().ToString("N"), vec, text, source));
        }
        await _vectorClient.UpsertAsync(list, ct);

        return Succeed(true);
    }
}