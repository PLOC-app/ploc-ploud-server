using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Headers;
using Microsoft.Extensions.Primitives;
using System.Collections.Generic;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public static class TranslationLanguage
    {
        public const string Parameter = "language";

        public const string Header = "x-ploc-language";

        private const string DefaultLanguage = "en";

        public static TranslationsModel Find(ITranslationService translationService, IQueryCollection query, IHeaderDictionary headers)
        {
            if (!translationService.IsAvailable)
            {
                return new TranslationsModel(null, new Dictionary<string, string>());
            }

            if (query.TryGetValue(Parameter, out StringValues languages))
            {
                return (languages.Count == 1 ? translationService.Find(languages[0]) : null)
                    ?? throw new CellarRequestException(CellarErrors.InvalidParameter, Parameter);
            }

            return GetPreferred(headers)
                .Select(language => translationService.Find(GetPrimaryLanguage(language)))
                .FirstOrDefault(translations => translations != null)
                ?? translationService.Find(DefaultLanguage);
        }

        public static IQueryCollection RemoveFrom(IQueryCollection query)
        {
            return new QueryCollection(query.Where(parameter => parameter.Key != Parameter).ToDictionary(parameter => parameter.Key, parameter => parameter.Value));
        }

        private static IEnumerable<string> GetPreferred(IHeaderDictionary headers)
        {
            return headers[Header]
                .Where(language => language != null)
                .Concat(new RequestHeaders(headers).AcceptLanguage
                    .Where(language => language.Quality != 0)
                    .OrderByDescending(language => language.Quality ?? 1)
                    .Select(language => language.Value.Value));
        }

        private static string GetPrimaryLanguage(string language)
        {
            return language.Trim().Split('-', '_')[0];
        }
    }
}
