using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;
using Ploc.Ploud.Library;
using System;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api.Controllers.V2
{
    [Route("v2/cellar")]
    [PloudRead]
    public class CellarController : V2ControllerBase
    {
        private readonly ICellarService cellarService;
        private readonly ILogger logger;

        public CellarController(ICellarService cellarService, ILogger<CellarController> logger)
        {
            this.cellarService = cellarService;
            this.logger = logger;
        }

        [HttpGet]
        public Task<IActionResult> GetSummary()
        {
            return this.ReadAsync(async () => Json(await this.cellarService.GetSummaryAsync(this.Cellar, this.Request.Query)));
        }

        [HttpGet("{type}")]
        public Task<IActionResult> List(string type)
        {
            return this.ReadAsync(async () => Json(await this.cellarService.ListAsync(this.Cellar, type, this.Request.Query)));
        }

        [HttpGet("{type}/{id}")]
        public Task<IActionResult> Get(string type, string id)
        {
            return this.ReadAsync(async () => Json(await this.cellarService.GetAsync(this.Cellar, type, id, this.Request.Query)));
        }

        [HttpGet("documents/{id}/content")]
        public Task<IActionResult> GetDocumentContent(string id)
        {
            return this.ReadAsync(async () =>
            {
                CellarDocumentContent content = await this.cellarService.GetDocumentContentAsync(this.Cellar, id, this.Request.Query);
                this.Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";

                return this.File(content.Data, content.ContentType, content.FileName);
            });
        }

        private async Task<IActionResult> ReadAsync(Func<Task<IActionResult>> read)
        {
            try
            {
                return await read();
            }
            catch (CellarRequestException exception)
            {
                return this.Error(StatusCodes.Status400BadRequest, exception.Error, exception.Parameter);
            }
            catch (CellarNotFoundException exception)
            {
                return this.Error(StatusCodes.Status404NotFound, exception.Error);
            }
            catch (CellarUnavailableException exception)
            {
                this.logger.LogError("Cellar.Read(), Reason = {Reason}", exception.Reason);

                return this.Error(StatusCodes.Status503ServiceUnavailable, CellarErrors.CellarUnavailable);
            }
        }
    }
}
