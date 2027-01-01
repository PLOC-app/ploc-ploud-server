using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public class PloudAccessHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "PloudAccess";

        public const string AccessClaimType = "ploud:access";

        private readonly IPloudAccessService ploudAccessService;
        private bool isUnavailable;

        public PloudAccessHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory loggerFactory,
            UrlEncoder urlEncoder,
            IPloudAccessService ploudAccessService)
            : base(options, loggerFactory, urlEncoder)
        {
            this.ploudAccessService = ploudAccessService;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string token = BearerToken.Read(this.Request);

            if (token == null)
            {
                return AuthenticateResult.NoResult();
            }

            PloudAccessResult result = await this.ploudAccessService.AuthenticateAsync(token, this.Context.RequestAborted);

            if (result.Status == PloudAccessStatus.Unavailable)
            {
                this.isUnavailable = true;

                return AuthenticateResult.Fail("Authorization service unavailable");
            }

            if (result.Status != PloudAccessStatus.Ok)
            {
                return AuthenticateResult.Fail("Access denied");
            }

            this.Context.Features.Set<PloudAccess>(result.Access);

            ClaimsIdentity identity = new ClaimsIdentity(new[] { new Claim(AccessClaimType, result.Access.Access) }, this.Scheme.Name);

            return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), this.Scheme.Name));
        }

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            if (this.isUnavailable)
            {
                return this.WriteErrorAsync(StatusCodes.Status503ServiceUnavailable);
            }

            this.Response.Headers.WWWAuthenticate = BearerToken.Scheme;

            return this.WriteErrorAsync(StatusCodes.Status401Unauthorized);
        }

        protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
        {
            return this.WriteErrorAsync(StatusCodes.Status403Forbidden);
        }

        private Task WriteErrorAsync(int statusCode)
        {
            this.Response.StatusCode = statusCode;
            this.Response.Headers.CacheControl = "no-store";

            return this.Response.WriteAsJsonAsync(new { Status = Config.Error });
        }
    }
}
