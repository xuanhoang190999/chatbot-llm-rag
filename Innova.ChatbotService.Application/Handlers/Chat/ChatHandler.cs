using Innova.ChatbotService.Application.Queries;
using Innova.ChatbotService.Core.Interfaces;
using Innova.ChatbotService.Core.Models;
using MediatR;

namespace Innova.ChatbotService.Application.Handlers.Chat;

public class ChatHandler : IRequestHandler<ChatQuery, ServiceResult<string>>
{
    private readonly IChatPipeline _chatPipeline;

    public ChatHandler(IChatPipeline chatPipeline)
    {
        _chatPipeline = chatPipeline;
    }

    public async Task<ServiceResult<string>> Handle(ChatQuery request, CancellationToken ct)
    {
        return await _chatPipeline.MessageAsync(request.ChatModel, ct);
    }
}
