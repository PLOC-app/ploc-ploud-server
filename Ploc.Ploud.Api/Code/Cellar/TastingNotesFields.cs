using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Ploc.Ploud.Api
{
    public sealed class TastingNotesFields
    {
        private const int MealsType = 128;

        private const int PeopleType = 512;

        private const int PlaceType = 2048;

        private const int CommentsType = 8192;

        private const string TypeProperty = "t";

        private const string ValuesProperty = "v";

        private const string ChildrenProperty = "f";

        private const string NameProperty = "n";

        private TastingNotesFields(IReadOnlyList<JsonElement> fields)
        {
            this.Comments = GetText(fields, CommentsType);
            this.Place = GetText(fields, PlaceType);
            this.People = GetText(fields, PeopleType);
            this.Meals = GetText(fields, MealsType);
        }

        public string Comments { get; }

        public string Place { get; }

        public string People { get; }

        public string Meals { get; }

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
                    return new TastingNotesFields(GetItems(document.RootElement)
                        .SelectMany(field => GetItems(field, ChildrenProperty).Prepend(field))
                        .ToList());
                }
            }
            catch (JsonException)
            {
                return new TastingNotesFields([]);
            }
        }

        private static string GetText(IReadOnlyList<JsonElement> fields, int type)
        {
            JsonElement field = fields.FirstOrDefault(candidate => IsTypeOf(candidate, type));

            return CellarValues.Text(string.Join(", ", GetItems(field, ValuesProperty).Select(GetValue).Where(value => !string.IsNullOrWhiteSpace(value))));
        }

        private static bool IsTypeOf(JsonElement field, int type)
        {
            return field.ValueKind == JsonValueKind.Object
                && field.TryGetProperty(TypeProperty, out JsonElement value)
                && value.ValueKind == JsonValueKind.Number
                && value.TryGetInt32(out int types)
                && (types & type) == type;
        }

        private static string GetValue(JsonElement value)
        {
            return value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Object when value.TryGetProperty(NameProperty, out JsonElement name) && name.ValueKind == JsonValueKind.String => name.GetString(),
                _ => null
            };
        }

        private static IEnumerable<JsonElement> GetItems(JsonElement element, string property)
        {
            return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out JsonElement items)
                ? GetItems(items)
                : [];
        }

        private static IEnumerable<JsonElement> GetItems(JsonElement items)
        {
            return items.ValueKind == JsonValueKind.Array ? items.EnumerateArray() : [];
        }
    }
}
