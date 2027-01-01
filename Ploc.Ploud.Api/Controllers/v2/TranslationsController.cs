using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace Ploc.Ploud.Api.Controllers.V2
{
    [Route("v2/translations")]
    [AllowAnonymous]
    public class TranslationsController : V2ControllerBase
    {
        private const string TranslationsNotFound = "translations_not_found";

        private readonly ITranslationService translationService;

        public TranslationsController(ITranslationService translationService)
        {
            this.translationService = translationService;
        }

        [HttpGet]
        public IActionResult Get()
        {
            string unknownParameter = this.Request.Query.Keys.FirstOrDefault(name => name != TranslationLanguage.Parameter);

            if (unknownParameter != null)
            {
                return this.Error(StatusCodes.Status400BadRequest, CellarErrors.UnknownParameter, unknownParameter);
            }

            if (!this.translationService.IsAvailable)
            {
                return this.Error(StatusCodes.Status404NotFound, TranslationsNotFound);
            }

            try
            {
                return Json(TranslationLanguage.Find(this.translationService, this.Request.Query, this.Request.Headers));
            }
            catch (CellarRequestException exception)
            {
                return this.Error(exception.StatusCode, exception.Error, exception.Parameter);
            }
        }

        [HttpGet("languages")]
        public IActionResult GetLanguages()
        {
            if (this.Request.Query.Count > 0)
            {
                return this.Error(StatusCodes.Status400BadRequest, CellarErrors.UnknownParameter, this.Request.Query.Keys.First());
            }

            return this.translationService.IsAvailable
                ? Json(new LanguagesModel(this.translationService.Languages))
                : this.Error(StatusCodes.Status404NotFound, TranslationsNotFound);
        }
    }
}
