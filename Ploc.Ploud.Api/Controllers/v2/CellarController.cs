using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;
using Ploc.Ploud.Library;
using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api.Controllers.V2
{
    [Route("v2/cellar")]
    [PloudRead]
    [RawForm]
    public class CellarController : V2ControllerBase
    {
        private const string DocumentsType = "documents";

        private readonly ICellarService cellarService;
        private readonly ICellarWriteService cellarWriteService;
        private readonly ICellarChangeNotifier cellarChangeNotifier;
        private readonly ILogger logger;

        public CellarController(
            ICellarService cellarService,
            ICellarWriteService cellarWriteService,
            ICellarChangeNotifier cellarChangeNotifier,
            ILogger<CellarController> logger)
        {
            this.cellarService = cellarService;
            this.cellarWriteService = cellarWriteService;
            this.cellarChangeNotifier = cellarChangeNotifier;
            this.logger = logger;
        }

        [HttpGet]
        public Task<IActionResult> GetSummary()
        {
            return this.HandleAsync(async () => Json(await this.cellarService.GetSummaryAsync(this.Cellar, this.Request.Query, this.Request.Headers)));
        }

        [HttpGet("{type}")]
        public Task<IActionResult> List(string type)
        {
            return this.HandleAsync(async () => Json(await this.cellarService.ListAsync(this.Cellar, type, this.Request.Query, this.Request.Headers)));
        }

        [HttpGet("{type}/{id}")]
        public Task<IActionResult> Get(string type, string id)
        {
            return this.HandleAsync(async () => Json(await this.cellarService.GetAsync(this.Cellar, type, id, this.Request.Query, this.Request.Headers)));
        }

        [HttpGet("stats/{type}")]
        public Task<IActionResult> GetStats(string type)
        {
            return this.HandleAsync(async () => Json(await this.cellarService.GetStatsAsync(this.Cellar, type, this.Request.Query)));
        }

        [HttpGet("issues")]
        public Task<IActionResult> GetIssues()
        {
            return this.HandleAsync(async () => Json(await this.cellarService.GetIssuesAsync(this.Cellar, this.Request.Query)));
        }

        [HttpGet("tasting-note-templates")]
        public Task<IActionResult> ListTemplates()
        {
            return this.HandleAsync(async () => Json(await this.cellarService.GetTemplatesAsync(this.Cellar, this.Request.Query, this.Request.Headers)));
        }

        [HttpGet("tasting-note-templates/{name}")]
        public Task<IActionResult> GetTemplate(string name)
        {
            return this.HandleAsync(async () => Json(await this.cellarService.GetTemplateAsync(this.Cellar, name, this.Request.Query, this.Request.Headers)));
        }

        [HttpPost("tasting-note-templates")]
        [PloudWrite]
        public Task<IActionResult> CreateTemplate()
        {
            return this.HandleAsync(async () => Json(await this.cellarWriteService.CreateTemplateAsync(this.Cellar, await this.ReadBodyAsync()), StatusCodes.Status201Created));
        }

        [HttpDelete("tasting-note-templates/{name}")]
        [PloudWrite]
        public Task<IActionResult> DeleteTemplate(string name)
        {
            return this.HandleAsync(async () => Json(await this.cellarWriteService.DeleteTemplateAsync(this.Cellar, name, this.Request.Query)));
        }

        [HttpGet("documents/{id}/content")]
        public Task<IActionResult> GetDocumentContent(string id)
        {
            return this.HandleAsync(async () =>
            {
                CellarDocumentContent content = await this.cellarService.GetDocumentContentAsync(this.Cellar, id, this.Request.Query);
                this.Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";

                return this.File(content.Data, content.ContentType, content.FileName);
            });
        }

        [HttpPost("{type}")]
        [PloudWrite]
        public Task<IActionResult> Create(string type)
        {
            if (type == DocumentsType && DocumentForm.IsUsed(this.Request))
            {
                return this.WriteAsync(async () => await this.cellarWriteService.CreateDocumentAsync(this.Cellar, await this.ReadFormAsync(), this.HttpContext.RequestAborted), StatusCodes.Status201Created);
            }

            return this.WriteAsync(async () => await this.cellarWriteService.CreateAsync(this.Cellar, type, await this.ReadBodyAsync(type == DocumentsType), this.HttpContext.RequestAborted), StatusCodes.Status201Created);
        }

        [HttpPost("racks/{id}/duplicate")]
        [PloudWrite]
        public Task<IActionResult> DuplicateRack(string id)
        {
            return this.WriteAsync(() =>
            {
                CellarRequest.RejectParameters(this.Request.Query);

                return this.cellarWriteService.DuplicateRackAsync(this.Cellar, id);
            }, StatusCodes.Status201Created);
        }

        [HttpPatch("{type}/{id}")]
        [PloudWrite]
        public Task<IActionResult> Update(string type, string id)
        {
            return this.WriteAsync(async () => await this.cellarWriteService.UpdateAsync(this.Cellar, type, id, await this.ReadBodyAsync()));
        }

        [HttpDelete("{type}/{id}")]
        [PloudWrite]
        public Task<IActionResult> Delete(string type, string id)
        {
            return this.WriteAsync(() => this.cellarWriteService.DeleteAsync(this.Cellar, type, id, this.Request.Query));
        }

        [HttpPost("batch")]
        [PloudWrite]
        public Task<IActionResult> Batch()
        {
            return this.WriteAsync(async () => await this.cellarWriteService.ApplyBatchAsync(this.Cellar, await this.ReadBodyAsync(true), this.HttpContext.RequestAborted));
        }

        [HttpPost("optimize")]
        [PloudWrite]
        public Task<IActionResult> Optimize()
        {
            return this.HandleAsync(async () => Json(await this.cellarWriteService.OptimizeAsync(this.Cellar, this.Request.Query)));
        }

        private Task<JsonElement> ReadBodyAsync(bool hasDocuments = false)
        {
            CellarRequest.RejectParameters(this.Request.Query);

            return CellarBody.ReadAsync(this.Request, hasDocuments ? CellarBody.MaxLengthWithDocuments : CellarBody.MaxLength);
        }

        private Task<DocumentForm> ReadFormAsync()
        {
            CellarRequest.RejectParameters(this.Request.Query);

            return DocumentForm.ReadAsync(this.Request);
        }

        private Task<IActionResult> WriteAsync(Func<Task<CellarChangesModel>> write, int statusCode = StatusCodes.Status200OK)
        {
            return this.HandleAsync(async () =>
            {
                CellarChangesModel changes = await write();

                if (!changes.IsEmpty)
                {
                    this.cellarChangeNotifier.Notify(this.Cellar, BearerToken.Read(this.Request));
                }

                return Json(changes, statusCode);
            });
        }

        private async Task<IActionResult> HandleAsync(Func<Task<IActionResult>> handle)
        {
            try
            {
                return await handle();
            }
            catch (CellarException exception)
            {
                return this.Error(exception.StatusCode, exception.Error, exception.Parameter, exception.Operation);
            }
            catch (CellarCorruptedException exception)
            {
                this.logger.LogError("Cellar.Corrupted(), Errors = {Errors}", string.Join(" | ", exception.Errors));

                return this.Error(StatusCodes.Status500InternalServerError, CellarErrors.CellarCorrupted, count: exception.Errors.Count);
            }
            catch (CellarUnavailableException exception)
            {
                this.logger.LogError("Cellar.{Action}(), Reason = {Reason}", HttpMethods.IsGet(this.Request.Method) ? "Read" : "Write", exception.Reason);

                return this.Error(StatusCodes.Status503ServiceUnavailable, CellarErrors.CellarUnavailable);
            }
        }
    }
}
