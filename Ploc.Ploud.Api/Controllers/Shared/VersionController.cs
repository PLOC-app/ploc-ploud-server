using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Ploc.Ploud.Api.Controllers
{
    [Route("[controller]")]
    [ApiController]
    [EnableCors(PloudV2.CorsPolicy)]
    public class VersionController : ApiControllerBase
    {
        private readonly PloudSettings ploudSettings;

        public VersionController(PloudSettings ploudSettings)
        {
            this.ploudSettings = ploudSettings;
        }

        [HttpGet]
        public IActionResult Get()
        {
            HttpContext httpContext = Request.HttpContext;
            
            string apiUrl = this.GetApiUrlFromHttpContext(httpContext);
            
            var success = new
            {
                Status = Config.Success,
                Version = GetType().Assembly.GetName().Version.ToString(),
                Endpoint = apiUrl,
                GitHub = "https://github.com/PLOC-app/ploc-ploud-server/",
                Features = new
                {
                    Api = this.ploudSettings.Features.IsApiEnabled,
                    Web = this.ploudSettings.Features.IsWebAvailable
                }
            };

            return this.Ok(success);
        }

        private string GetApiUrlFromHttpContext(HttpContext httpContext)
        {
            return string.Format("{0}://{1}/{2}/", httpContext.Request.Scheme, httpContext.Request.Host, Config.CurrentVersion);
        }
    }
}
