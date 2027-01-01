using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Ploc.Ploud.Api
{
    public sealed class TastingNotesFields
    {
        private readonly IReadOnlyList<(string Section, TastingNotesField Field)> fields;

        private TastingNotesFields(IReadOnlyList<(string Section, TastingNotesField Field)> fields)
        {
            this.fields = fields;
        }

        public string Place
        {
            get { return this.GetText(TastingNotesField.PlaceType); }
        }

        public string People
        {
            get { return this.GetText(TastingNotesField.PeopleType); }
        }

        public string Meals
        {
            get { return this.GetText(TastingNotesField.MealsType); }
        }

        public IReadOnlyList<AromaModel> Aromas
        {
            get { return this.Find(TastingNotesField.AromasType) as IReadOnlyList<AromaModel> ?? Array.Empty<AromaModel>(); }
        }

        public static TastingNotesFields Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new TastingNotesFields([]);
            }

            try
            {
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    return new TastingNotesFields(TastingNotesField.GetItems(document.RootElement).SelectMany(ParseSection).Where(item => item.Field != null).ToList());
                }
            }
            catch (Exception exception) when (exception is JsonException or InvalidOperationException)
            {
                return new TastingNotesFields([]);
            }
        }

        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, object>> ToModel()
        {
            Dictionary<string, IReadOnlyDictionary<string, object>> sections = new Dictionary<string, IReadOnlyDictionary<string, object>>(StringComparer.Ordinal);

            foreach (IGrouping<string, TastingNotesField> section in this.fields.GroupBy(item => item.Section, item => item.Field, StringComparer.Ordinal))
            {
                sections.Add(section.Key, section.DistinctBy(field => field.Name, StringComparer.Ordinal).ToDictionary(field => field.Name, field => field.Value, StringComparer.Ordinal));
            }

            return sections.Count == 0 ? null : sections;
        }

        private static IEnumerable<(string Section, TastingNotesField Field)> ParseSection(JsonElement element)
        {
            string section = TastingNotesField.GetSection(element);

            return TastingNotesField.GetItems(element, TastingNotesField.ChildrenProperty)
                .Select(child => (section, TastingNotesField.Parse(child)))
                .Prepend((TastingNotesField.DefaultSection, TastingNotesField.Parse(element)));
        }

        private string GetText(int type)
        {
            return this.Find(type) as string;
        }

        private object Find(int type)
        {
            return this.fields.Select(item => item.Field).FirstOrDefault(field => field.IsTypeOf(type))?.Value;
        }
    }
}
