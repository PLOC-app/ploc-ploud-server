using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api.Controllers.V2
{
    [Route("v2/token")]
    [PloudRead]
    public class TokenController : V2ControllerBase
    {
        private readonly IPloudAccessService ploudAccessService;

        public TokenController(IPloudAccessService ploudAccessService)
        {
            this.ploudAccessService = ploudAccessService;
        }

        [HttpGet]
        public IActionResult Get()
        {
            return this.Ok(new
            {
                Access = this.Access.Access,
                Expires = this.Access.Expires.UtcDateTime
            });
        }

        [HttpPost("renew")]
        public async Task<IActionResult> Renew()
        {
            PloudAccessRenewal renewal = await this.ploudAccessService.RenewAsync(BearerToken.Read(this.Request));

            if (renewal.Status != PloudAccessStatus.Ok)
            {
                return this.Error(renewal.Status);
            }

            return this.Ok(new
            {
                Expires = renewal.Expires.UtcDateTime
            });
        }

        [HttpPost("revoke")]
        public async Task<IActionResult> Revoke()
        {
            PloudAccessStatus status = await this.ploudAccessService.RevokeAsync(BearerToken.Read(this.Request));

            if (status != PloudAccessStatus.Ok)
            {
                return this.Error(status);
            }

            return this.Ok(new
            {
                Status = Config.Success
            });
        }

        private IActionResult Error(PloudAccessStatus status)
        {
            return status == PloudAccessStatus.Denied ? this.Forbid() : this.ServiceUnavailable();
        }
    }
}
