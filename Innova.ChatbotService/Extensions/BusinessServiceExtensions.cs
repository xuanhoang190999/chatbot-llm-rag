using Innova.ChatbotService.Application.Handlers.Ingest;
using Innova.ChatbotService.Core.Interfaces;
using Innova.ChatbotService.Infrastructure.EmbeddingProviders;
using Innova.ChatbotService.Infrastructure.Tools;
using Innova.ChatbotService.Infrastructure.Vectors;
using Innova.ChatbotService.Shared.AppSettings;
using OpenAI.Chat;
using OpenAI.Embeddings;
using Rag.Pipelines;

namespace Innova.ChatbotService.WebApi.Extensions;

public static class BusinessServiceExtensions
{
    public static IServiceCollection RegisterBusinessServices(this IServiceCollection services)
    {
        services.AddSingleton<IEmbeddingService, OpenAIEmbeddingProvider>();
        services.AddSingleton<IRagIngestPipeline, IngestPipeline>();
        services.AddSingleton<IQdrantClient, QdrantHttpClient>();
        services.AddSingleton<IChatPipeline, ChatPipeline2>();
        services.AddSingleton<ISqlExecutor, SqlExecutor>();
        services.AddSingleton<SearchDocsTool>();

        return services;
    }

    public static IServiceCollection RegisterMediatRServices(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssemblies(
                typeof(IngestCommandHandler).Assembly
            )
        );

        return services;
    }

    public static IServiceCollection RegisterClientServices(this IServiceCollection services, AppSetting appSetting)
    {
        services.AddSingleton(new EmbeddingClient(appSetting.OpenAI.EmbedModel, appSetting.OpenAI.ApiKey));
        services.AddSingleton(new ChatClient(appSetting.OpenAI.ChatModel, appSetting.OpenAI.ApiKey));

        return services;
    }
}
