using Innova.ChatbotService.Shared.AppSettings;
using Innova.ChatbotService.WebApi.Extensions;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.OpenApi.Models;
using Serilog;

try
{
    var builder = WebApplication.CreateBuilder(args);

    if (builder.Environment.IsDevelopment())
    {
        builder.Configuration.AddUserSecrets<Program>(optional: true);
    }

    // Load config (appsettings + env)
    var configuration = builder.Configuration.Get<AppSetting>() ?? new AppSetting();

    // Add services to the container.
    builder.Services.AddSingleton(configuration);
    builder.Services.AddHttpClient();

    builder.Services.RegisterBusinessServices();
    builder.Services.RegisterMediatRServices();
    builder.Services.RegisterClientServices(configuration);

    builder.Services.Configure<FormOptions>(o =>
    {
        o.MultipartBodyLengthLimit = 1024L * 1024L * 200L; // 200MB
    });

    builder.Services.AddControllers();
    builder.Services.AddSwaggerGen(c => c.SwaggerDoc("v1", new OpenApiInfo { Title = "Innova Chatbot API", Version = "v1" }));

    var app = builder.Build();
    app.UseSwagger();
    app.UseSwaggerUI();

    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Error(ex, "********* Innova.ChatbotService API => Host terminated unexpectedly *********");
}
finally
{
    Log.Information("********* Innova.ChatbotService API => Server Shutting down... *********");
    Log.CloseAndFlush();
}