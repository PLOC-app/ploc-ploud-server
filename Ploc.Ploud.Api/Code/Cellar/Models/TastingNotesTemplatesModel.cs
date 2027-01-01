using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record TastingNotesTemplatesModel(IReadOnlyList<TastingNotesTemplateModel> Items, IReadOnlyDictionary<string, string> Translations);
}
