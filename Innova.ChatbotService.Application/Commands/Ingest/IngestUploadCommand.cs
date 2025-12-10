using Innova.ChatbotService.Core.Models;
using MediatR;

namespace Innova.ChatbotService.Application.Commands.Ingest;

public class IngestUploadCommand : IRequest<ServiceResult<bool>>
{
    public IEnumerable<(string Text, string? Source)> Chunks { get; set; }
}
