using Innova.ChatbotService.Core.Models;

namespace Innova.ChatbotService.Core.Interfaces;

public interface IRagIngestPipeline
{
    Task<ServiceResult<bool>> IngestAsync(IEnumerable<(string Text, string? Source)> chunks, CancellationToken ct = default);
}
