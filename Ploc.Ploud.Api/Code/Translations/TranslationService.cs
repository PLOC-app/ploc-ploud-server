using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace Ploc.Ploud.Api
{
    public sealed class TranslationService : ITranslationService
    {
        private const string ResourcePrefix = "Translations.";

        private static readonly LanguageModel[] SupportedLanguages =
        {
            new LanguageModel("fr", "Français", "🇫🇷"),
            new LanguageModel("en", "English", "🇬🇧"),
            new LanguageModel("es", "Español", "🇪🇸"),
            new LanguageModel("de", "Deutsch", "🇩🇪"),
            new LanguageModel("it", "Italiano", "🇮🇹"),
            new LanguageModel("pt", "Português", "🇵🇹")
        };

        private readonly IReadOnlyDictionary<string, TranslationsModel> translations;

        public TranslationService()
            : this(ReadResources())
        {
        }

        public TranslationService(IReadOnlyDictionary<string, Dictionary<string, string>> resources)
        {
            this.translations = resources.ToDictionary(
                resource => resource.Key,
                resource => new TranslationsModel(resource.Key, resource.Value.ToDictionary(text => TranslationKeys.GetName(text.Key), text => text.Value)),
                StringComparer.OrdinalIgnoreCase);
            this.Languages = SupportedLanguages.Where(language => this.translations.ContainsKey(language.Code)).ToList();
        }

        public IReadOnlyList<LanguageModel> Languages { get; }

        public bool IsAvailable
        {
            get
            {
                return this.translations.Count > 0;
            }
        }

        public TranslationsModel Find(string language)
        {
            return this.translations.GetValueOrDefault(language);
        }

        private static IReadOnlyDictionary<string, Dictionary<string, string>> ReadResources()
        {
            Assembly assembly = typeof(TranslationService).Assembly;

            return assembly.GetManifestResourceNames()
                .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
                .ToDictionary(name => name.Substring(ResourcePrefix.Length), name => ReadResource(assembly, name));
        }

        private static Dictionary<string, string> ReadResource(Assembly assembly, string name)
        {
            using (Stream stream = assembly.GetManifestResourceStream(name))
            {
                return JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
            }
        }
    }
}
