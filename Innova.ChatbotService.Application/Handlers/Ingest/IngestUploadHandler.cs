using Innova.ChatbotService.Application.Commands.Ingest;
using Innova.ChatbotService.Core.Interfaces;
using Innova.ChatbotService.Core.Models;
using MediatR;

namespace Innova.ChatbotService.Application.Handlers.Ingest;

public class IngestCommandHandler : IRequestHandler<IngestUploadCommand, ServiceResult<bool>>
{
    private readonly IRagIngestPipeline _pipeline;

    public IngestCommandHandler(IRagIngestPipeline pipeline)
    {
        _pipeline = pipeline;
    }

    public async Task<ServiceResult<bool>> Handle(IngestUploadCommand request, CancellationToken ct)
    {
        return await _pipeline.IngestAsync(request.Chunks, ct);
    }
}