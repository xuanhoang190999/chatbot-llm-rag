using Innova.ChatbotService.WebApi.Models;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Serilog;

namespace Innova.ChatbotService.WebApi.Controllers
{
    [ApiController]
    public abstract class BaseController : ControllerBase
    {
        protected new OkObjectResult Ok()
        {
            return base.Ok(ResultModel.Create());
        }

        protected new OkObjectResult Ok(object value)
        {
            return base.Ok(ResultModel.Create(data: value));
        }

        protected OkObjectResult ErrorMessage(string msg)
        {
            Log.Error($"********* An error has occurred while executing the request ********* => Message: {msg}");

            return base.Ok(ResultModel.Create(ok: false, message: msg));
        }

        protected BadRequestObjectResult InvalidModel()
        {
            var modelErrors = ModelState.Where(x => x.Value.Errors.Any()).Select(x => new { Field = x.Key, Error = x.Value.Errors.First().ErrorMessage });
            Log.Error($"********* Invalid data provided ********* => Message: {JsonConvert.SerializeObject(modelErrors)}");

            return base.BadRequest(ResultModel.Create(ok: false, message: "Invalid data provided", data: modelErrors));
        }
    }
}
