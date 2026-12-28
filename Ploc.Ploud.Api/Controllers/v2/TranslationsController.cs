using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;
using System.Linq;

namespace Ploc.Ploud.Api.Controllers.V2
{
    [Route("v2/translations")]
    [AllowAnonymous]
    public class TranslationsController : V2ControllerBase
    {
        private const string LanguageParameter = "language";

        private const string DefaultLanguage = "en";

        private const string TranslationsNotFound = "translations_not_found";

        private readonly ITranslationService translationService;

        public TranslationsController(ITranslationService translationService)
        {
            this.translationService = translationService;
        }

        [HttpGet]
        public IActionResult Get()
        {
            string unknownParameter = this.Request.Query.Keys.FirstOrDefault(name => name != LanguageParameter);

            if (unknownParameter != null)
            {
                return this.Error(StatusCodes.Status400BadRequest, CellarErrors.UnknownParameter, unknownParameter);
            }

            if (!this.translationService.IsAvailable)
            {
                return this.Error(StatusCodes.Status404NotFound, TranslationsNotFound);
            }

            if (!this.Request.Query.TryGetValue(LanguageParameter, out StringValues languages))
            {
                return Json(this.FindPreferred());
            }

            TranslationsModel translations = languages.Count == 1 ? this.translationService.Find(languages[0]) : null;

            return translations == null
                ? this.Error(StatusCodes.Status400BadRequest, CellarErrors.InvalidParameter, LanguageParameter)
                : Json(translations);
        }

        private TranslationsModel FindPreferred()
        {
            return this.Request.GetTypedHeaders().AcceptLanguage
                .Where(language => language.Quality != 0)
                .OrderByDescending(language => language.Quality ?? 1)
                .Select(language => this.translationService.Find(GetPrimaryLanguage(language)))
                .FirstOrDefault(translations => translations != null)
                ?? this.translationService.Find(DefaultLanguage);
        }

        private static string GetPrimaryLanguage(StringWithQualityHeaderValue language)
        {
            return language.Value.Value.Split('-')[0];
        }
    }
}
