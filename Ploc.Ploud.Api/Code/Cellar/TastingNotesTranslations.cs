using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Ploc.Ploud.Api
{
    public static class TastingNotesTranslations
    {
        private const string DefaultSectionKey = "tsintroduction";

        public static IReadOnlyDictionary<string, string> Create(TranslationsModel translations, IEnumerable<IReadOnlyDictionary<string, IReadOnlyDictionary<string, object>>> sheets)
        {
            return Create(translations, sheets.Where(sheet => sheet != null).SelectMany(GetKeys));
        }

        public static IReadOnlyDictionary<string, string> Create(TranslationsModel translations, IEnumerable<TastingNotesTemplateModel> templates)
        {
            return Create(translations, templates.SelectMany(template => GetKeys(template.Fields)));
        }

        private static IReadOnlyDictionary<string, string> Create(TranslationsModel translations, IEnumerable<string> keys)
        {
            Dictionary<string, string> texts = new Dictionary<string, string>();

            foreach (string key in keys.Prepend(TastingNotesKeys.Color).Prepend(TastingNotesKeys.Date).Where(IsKey))
            {
                if (translations.Translations.TryGetValue(key == TastingNotesField.DefaultSection ? DefaultSectionKey : key, out string text))
                {
                    texts[key] = text;
                }
            }

            return texts;
        }

        private static bool IsKey(string key)
        {
            return key != null && (key == TastingNotesField.DefaultSection || TastingNotesKeys.Find(key) == key || TastingNotesOptions.IsKey(key));
        }

        private static IEnumerable<string> GetKeys(IReadOnlyDictionary<string, IReadOnlyDictionary<string, object>> sheet)
        {
            return sheet.SelectMany(section => section.Value.SelectMany(field => new[] { field.Key, field.Value as string }).Prepend(section.Key));
        }

        private static IEnumerable<string> GetKeys(JsonElement fields)
        {
            foreach (JsonElement section in TastingNotesField.GetItems(fields))
            {
                yield return TastingNotesField.GetSection(section);

                foreach (JsonElement field in TastingNotesField.GetItems(section, TastingNotesField.ChildrenProperty))
                {
                    yield return TastingNotesField.GetText(field, TastingNotesField.KeyProperty);

                    foreach (JsonElement option in TastingNotesField.GetItems(field, TastingNotesField.OptionsProperty))
                    {
                        yield return TastingNotesField.GetText(option, TastingNotesField.KeyProperty);
                    }
                }
            }
        }
    }
}
