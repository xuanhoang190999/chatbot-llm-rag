using System.Diagnostics;

namespace Innova.ChatbotService.Core.Models;

public class ServiceResult<T>
{
    public string? TrackId { get; set; } = Activity.Current?.TraceId.ToString();
    public bool Ok => string.IsNullOrWhiteSpace(Message);
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }

    public ServiceResult()
    {
    }

    public ServiceResult(string msg)
    {
        Message = msg;
    }

    public ServiceResult(T data) : base()
    {
        Data = data;
    }

    public ServiceResult(string msg, T? data = default) : base()
    {
        Message = msg;
        Data = data;
    }
}
