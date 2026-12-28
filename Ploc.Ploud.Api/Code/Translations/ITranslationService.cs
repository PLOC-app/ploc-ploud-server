namespace Ploc.Ploud.Api
{
    public interface ITranslationService
    {
        bool IsAvailable { get; }

        TranslationsModel Find(string language);
    }
}
