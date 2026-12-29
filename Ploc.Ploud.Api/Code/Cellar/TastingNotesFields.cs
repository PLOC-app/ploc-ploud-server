using System;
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

        private const int ServiceType = 1024;

        private const int CarafageType = 4096;

        private const int AromasType = 16384;

        private const int CaudalieType = 32768;

        private const string TypeProperty = "t";

        private const string ValuesProperty = "v";

        private const string ChildrenProperty = "f";

        private const string NameProperty = "n";

        private const string KeyProperty = "l";

        private const string HexProperty = "h";

        private TastingNotesFields(IReadOnlyList<JsonElement> fields)
        {
            this.Comments = GetText(fields, CommentsType);
            this.Place = GetText(fields, PlaceType);
            this.People = GetText(fields, PeopleType);
            this.Meals = GetText(fields, MealsType);
            this.Sheet = GetSheet(fields);
        }

        public string Comments { get; }

        public string Place { get; }

        public string People { get; }

        public string Meals { get; }

        public TastingNotesSheetModel Sheet { get; }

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
            catch (Exception exception) when (exception is JsonException or InvalidOperationException)
            {
                return new TastingNotesFields([]);
            }
        }

        private static string GetText(IReadOnlyList<JsonElement> fields, int type)
        {
            return GetText(fields.FirstOrDefault(field => IsTypeOf(field, type)));
        }

        private static string GetText(JsonElement field)
        {
            return CellarValues.Text(string.Join(CellarValues.ListSeparator + " ", GetItems(field, ValuesProperty).Select(GetValue).Where(value => !string.IsNullOrWhiteSpace(value))));
        }

        private static TastingNotesSheetModel GetSheet(IReadOnlyList<JsonElement> fields)
        {
            TastingNotesVisualModel visual = new TastingNotesVisualModel(
                GetOption(fields, "tsintensity"),
                GetOption(fields, "tslimpidity"),
                GetOption(fields, "tsshine"),
                GetOption(fields, "tsfluidity"));
            TastingNotesMouthModel mouth = new TastingNotesMouthModel(
                GetOption(fields, "tsattaque"),
                GetOption(fields, "tssugar"),
                GetOption(fields, "tsalcohol"),
                GetOption(fields, "tsacidity"),
                GetOption(fields, "tstannin"),
                GetOption(fields, "tssalty"),
                GetOption(fields, "tspersistence"),
                GetNumber(fields, CaudalieType));
            TastingNotesSheetModel sheet = new TastingNotesSheetModel(
                GetNumber(fields, CarafageType),
                GetNumber(fields, ServiceType),
                GetText(FindByKey(fields, "tswhiskytype")),
                visual == new TastingNotesVisualModel(null, null, null, null) ? null : visual,
                GetNose(fields),
                mouth == new TastingNotesMouthModel(null, null, null, null, null, null, null, null) ? null : mouth);

            return sheet == new TastingNotesSheetModel(null, null, null, null, null, null) ? null : sheet;
        }

        private static TastingNotesNoseModel GetNose(IReadOnlyList<JsonElement> fields)
        {
            string impression = GetOption(fields, "tsfeeling");
            string intensity = GetOption(fields, "tsintensityv");
            IReadOnlyList<AromaModel> aromas = GetItems(fields.FirstOrDefault(field => IsTypeOf(field, AromasType)), ValuesProperty)
                .Select(value => new AromaModel(CellarValues.Text(GetValue(value)), GetHex(value)))
                .Where(aroma => aroma.Name != null)
                .ToList();

            return impression == null && intensity == null && aromas.Count == 0 ? null : new TastingNotesNoseModel(impression, intensity, aromas);
        }

        private static string GetOption(IReadOnlyList<JsonElement> fields, string key)
        {
            JsonElement value = GetItems(FindByKey(fields, key), ValuesProperty).FirstOrDefault();
            string optionKey = GetString(value, KeyProperty);

            if (!string.IsNullOrWhiteSpace(optionKey))
            {
                return TastingNotesOptions.GetName(key, optionKey);
            }

            string text = CellarValues.Text(GetValue(value));

            return text == null ? null : TastingNotesOptions.GetName(key, text) ?? text;
        }

        private static float? GetNumber(IReadOnlyList<JsonElement> fields, int type)
        {
            JsonElement value = GetItems(fields.FirstOrDefault(field => IsTypeOf(field, type)), ValuesProperty).FirstOrDefault();

            return value.ValueKind == JsonValueKind.Number && value.TryGetSingle(out float number) && number > 0 && float.IsFinite(number) ? number : null;
        }

        private static string GetHex(JsonElement value)
        {
            string hex = GetString(value, HexProperty);

            return hex?.Length == 7 && hex[0] == '#' && hex.Skip(1).All(char.IsAsciiHexDigit) ? hex.ToLowerInvariant() : null;
        }

        private static JsonElement FindByKey(IReadOnlyList<JsonElement> fields, string key)
        {
            return fields.FirstOrDefault(field => string.Equals(GetString(field, KeyProperty), key, StringComparison.OrdinalIgnoreCase));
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
            return value.ValueKind == JsonValueKind.String ? value.GetString() : GetString(value, NameProperty);
        }

        private static string GetString(JsonElement element, string property)
        {
            return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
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
