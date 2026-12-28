using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record TranslationsModel(string Language, IReadOnlyDictionary<string, string> Translations);
}
