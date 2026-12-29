using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace Ploc.Ploud.Api.Controllers.V2
{
    [ApiController]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public abstract class V2ControllerBase : ApiControllerBase
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
        };

        private SyncSettings cellar;

        protected PloudAccess Access
        {
            get
            {
                return this.HttpContext.Features.GetRequiredFeature<PloudAccess>();
            }
        }

        protected SyncSettings Cellar
        {
            get
            {
                if (this.cellar == null)
                {
                    PloudSettings ploudSettings = this.HttpContext.RequestServices.GetRequiredService<PloudSettings>();
                    PloudAccess access = this.Access;

                    string directory = Path.Combine(ploudSettings.Directory, access.FolderName);

                    this.cellar = new SyncSettings(directory, Path.Combine(directory, access.FileName));
                }

                return this.cellar;
            }
        }

        protected static IActionResult Json(object value, int statusCode = StatusCodes.Status200OK)
        {
            return new JsonResult(value, JsonOptions) { StatusCode = statusCode };
        }

        protected IActionResult Error(int statusCode, string error, string parameter = null, int? operation = null, int? count = null)
        {
            return this.StatusCode(statusCode, new ErrorModel(Config.Error, error, parameter, operation, count));
        }

        protected IActionResult ServiceUnavailable()
        {
            return this.StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                Status = Config.Error
            });
        }
    }
}
