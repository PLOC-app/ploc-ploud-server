using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Ploc.Ploud.Api.Controllers.V2
{
    [Route("v2/sdk")]
    [AllowAnonymous]
    public class SdkController : V2ControllerBase
    {
        [HttpGet("ploud.js")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None)]
        public IActionResult GetScript()
        {
            this.Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";

            return this.File(JavaScriptSdk.Content, JavaScriptSdk.ContentType, null, JavaScriptSdk.EntityTag);
        }

        [HttpGet("version")]
        public IActionResult GetVersion()
        {
            return Json(new { JavaScriptSdk.Version });
        }
    }
}
