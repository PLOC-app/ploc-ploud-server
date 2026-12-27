using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Ploc.Ploud.Api.Controllers.V2
{
    [ApiController]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public abstract class V2ControllerBase : ApiControllerBase
    {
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

                    this.cellar = new SyncSettings(
                        ploudSettings.GetPloudDirectory(access.FolderName),
                        ploudSettings.GetPloudFilePath(access.FolderName, access.FileName));
                }

                return this.cellar;
            }
        }

        protected IActionResult Error(int statusCode, string error)
        {
            return this.StatusCode(statusCode, new
            {
                Status = Config.Error,
                Error = error
            });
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
