using Innova.ChatbotService.Core.Models;
using Serilog;

namespace Innova.ChatbotService.Core.Abstracts;

public abstract class BaseService
{
    protected ServiceResult<T> Succeed<T>()
    {
        return new ServiceResult<T>(default(T));
    }

    protected ServiceResult<T> Succeed<T>(T data)
    {
        return new ServiceResult<T>(data);
    }

    protected ServiceResult<T> Error<T>(string errorMsg = "")
    {
        return new ServiceResult<T>(errorMsg, default(T));
    }

    protected ServiceResult<T> Error<T>(T? data, Exception ex, string errorMsg = "")
    {
        Log.Error(ex, "******** An error has occurred has occurred while executing the request *******");
        return new ServiceResult<T>(errorMsg, data);
    }
}
