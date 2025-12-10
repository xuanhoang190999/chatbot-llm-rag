using Innova.ChatbotService.Core.Models;

namespace Innova.ChatbotService.Core.Interfaces;

public interface IChatPipeline
{
    Task<ServiceResult<string>> MessageAsync(ChatModel chatModel, CancellationToken ct = default);
}
