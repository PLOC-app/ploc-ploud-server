using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public interface ITranslationService
    {
        bool IsAvailable { get; }

        IReadOnlyList<LanguageModel> Languages { get; }

        TranslationsModel Find(string language);
    }
}
