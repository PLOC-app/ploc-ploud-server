using Microsoft.AspNetCore.Mvc;
using Ploc.Ploud.Api;
using Ploc.Ploud.Api.Controllers.V2;

namespace Ploc.Ploud.UnitTests.V2
{
    [Route("v2/probe")]
    public class AuthorizationProbeController : V2ControllerBase
    {
        [HttpGet("read")]
        [PloudRead]
        public IActionResult Read()
        {
            return this.Ok(new { Directory = this.Cellar.PloudDirectory, File = this.Cellar.PloudFilePath });
        }

        [HttpPut("write")]
        [PloudWrite]
        public IActionResult Write()
        {
            return this.Ok();
        }

        [HttpGet("undeclared")]
        public IActionResult Undeclared()
        {
            return this.Ok();
        }
    }
}
