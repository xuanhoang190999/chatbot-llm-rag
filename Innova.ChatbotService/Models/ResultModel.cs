using System.Diagnostics;

namespace Innova.ChatbotService.WebApi.Models;

public class ResultModel
{
    public string? TraceId { get; set; } = Activity.Current?.TraceId.ToString();

    public bool Ok { get; set; } = true;

    public string? Message { get; set; } = null;

    public object? Data { get; set; } = null;

    private ResultModel()
    { }

    private ResultModel(bool ok, string? message, object? data)
    {
        Ok = ok;
        Data = data;
        Message = message;
    }

    public static ResultModel Create()
    {
        return new ResultModel();
    }

    public static ResultModel Create(object data)
    {
        return new ResultModel(ok: true, message: null, data: data);
    }

    public static ResultModel Create(bool ok, string? message, object? data = null)
    {
        return new ResultModel(ok: ok, message: message, data: data);
    }
}