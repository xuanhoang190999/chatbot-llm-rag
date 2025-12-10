using Innova.ChatbotService.Application.Commands.Ingest;
using Innova.ChatbotService.Application.Queries;
using Innova.ChatbotService.WebApi.Models.Requests;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Innova.ChatbotService.WebApi.Controllers;

[ApiController]
[Route("chat")]
public class ChatController : BaseController
{
    private readonly IMediator _mediator;

    public ChatController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("messages")]
    public async Task<IActionResult> Messages([FromBody] ChatRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request?.Message))
            return ErrorMessage("Message is required.");

        var query = new ChatQuery { ChatModel =
            new Core.Models.ChatModel {
                Message = request.Message,
                TopK = request.TopK,
                MinScore = request.MinScore
            }};

        var result = await _mediator.Send(query);

        if (!result.Ok)
        {
            return ErrorMessage(result.Message);
        }

        return Ok(result?.Data ?? "");
    }
}
