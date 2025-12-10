using Innova.ChatbotService.Core.Models;
using MediatR;

namespace Innova.ChatbotService.Application.Queries;

public class ChatQuery : IRequest<ServiceResult<string>>
{
    public ChatModel ChatModel { get; set; }
}
