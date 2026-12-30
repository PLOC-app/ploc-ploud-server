using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Ploc.Ploud.Api
{
    public sealed class TastingNotesField
    {
        public const int SectionType = 1;

        public const int TextType = 2;

        public const int ColorType = 8;

        public const int DateType = 16;

        public const int SliderType = 32;

        public const int DropDownType = 64;

        public const int MealsType = 128;

        public const int PeopleType = 512;

        public const int ServiceType = 1024;

        public const int PlaceType = 2048;

        public const int CarafageType = 4096;

        public const int CommentsType = 8192;

        public const int AromasType = 16384;

        public const int CaudalieType = 32768;

        public const int SystemType = 65536;

        public const int PrivateType = 131072;

        public const int ShortcutType = 262144;

        public const string IdentifierProperty = "i";

        public const string TypeProperty = "t";

        public const string NameProperty = "n";

        public const string KeyProperty = "l";

        public const string IconProperty = "m";

        public const string HexProperty = "h";

        public const string ChildrenProperty = "f";

        public const string OptionsProperty = "o";

        public const string ValuesProperty = "v";

        public const string DefaultSection = "introduction";

        private static readonly (int Type, string Key)[] TypeKeys =
        {
            (AromasType, "tsaromas"),
            (ServiceType, "tsservice"),
            (CarafageType, "tscarafage"),
            (CaudalieType, "tscaudalie"),
            (PlaceType, "tsplace"),
            (PeopleType, "tspeople"),
            (MealsType, "tsmeals"),
            (CommentsType, "tscomments")
        };

        private TastingNotesField(JsonElement element, int type)
        {
            string key = GetText(element, KeyProperty);
            this.Type = type;
            this.Key = TastingNotesKeys.Find(key) ?? key;
            this.Name = this.Key ?? GetText(element, NameProperty) ?? TypeKeys.FirstOrDefault(item => this.IsTypeOf(item.Type)).Key;
            this.Value = this.GetValue(element);
        }

        public int Type { get; }

        public string Key { get; }

        public string Name { get; }

        public object Value { get; }

        public bool IsAromas
        {
            get { return this.IsTypeOf(AromasType); }
        }

        public bool IsNumber
        {
            get { return !this.IsAromas && (this.IsTypeOf(ServiceType) || this.IsTypeOf(CarafageType) || this.IsTypeOf(CaudalieType)); }
        }

        public bool IsChoice
        {
            get { return !this.IsAromas && !this.IsNumber && (this.IsTypeOf(SliderType) || this.IsTypeOf(DropDownType)); }
        }

        private bool IsVisible
        {
            get { return this.Name != null && !this.IsTypeOf(ColorType) && !this.IsTypeOf(DateType) && (this.IsAromas || this.IsNumber || this.IsChoice || this.IsText); }
        }

        private bool IsText
        {
            get { return this.IsTypeOf(TextType) || TypeKeys.Any(item => this.IsTypeOf(item.Type)); }
        }

        public static TastingNotesField Parse(JsonElement element)
        {
            TastingNotesField field = new TastingNotesField(element, GetType(element));

            return field.IsVisible ? field : null;
        }

        public static string GetSection(JsonElement element)
        {
            string key = GetText(element, KeyProperty);

            return TastingNotesKeys.Find(key) ?? key ?? GetText(element, NameProperty) ?? DefaultSection;
        }

        public static IEnumerable<JsonElement> GetItems(JsonElement element, string property)
        {
            return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out JsonElement items)
                ? GetItems(items)
                : [];
        }

        public static IEnumerable<JsonElement> GetItems(JsonElement items)
        {
            return items.ValueKind == JsonValueKind.Array ? items.EnumerateArray() : [];
        }

        public static int GetType(JsonElement element)
        {
            return element.ValueKind == JsonValueKind.Object
                && element.TryGetProperty(TypeProperty, out JsonElement value)
                && value.ValueKind == JsonValueKind.Number
                && value.TryGetInt32(out int type) ? type : 0;
        }

        public string GetOption(JsonElement option)
        {
            if (option.ValueKind != JsonValueKind.String && GetText(option, KeyProperty) is string key)
            {
                return TastingNotesOptions.FindKey(this.Key, key) ?? key;
            }

            string text = GetLabel(option);

            return text == null ? null : TastingNotesOptions.FindKey(this.Key, text) ?? text;
        }

        public bool IsTypeOf(int type)
        {
            return (this.Type & type) == type;
        }

        private static float? GetNumber(JsonElement value)
        {
            return value.ValueKind == JsonValueKind.Number && value.TryGetSingle(out float number) && number > 0 && float.IsFinite(number) ? number : null;
        }

        private static string GetHex(JsonElement value)
        {
            string hex = GetText(value, HexProperty);

            return CellarValues.ParseColor(hex) == null ? null : hex.ToLowerInvariant();
        }

        private static string GetLabel(JsonElement value)
        {
            return value.ValueKind == JsonValueKind.String ? CellarValues.Text(value.GetString()) : GetText(value, NameProperty);
        }

        private static string GetText(JsonElement element, string property)
        {
            return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.String
                ? CellarValues.Text(value.GetString())
                : null;
        }

        private object GetValue(JsonElement element)
        {
            IEnumerable<JsonElement> values = GetItems(element, ValuesProperty);

            if (this.IsAromas)
            {
                List<AromaModel> aromas = values.Select(value => new AromaModel(GetLabel(value), GetHex(value))).Where(aroma => aroma.Name != null).ToList();

                return aromas.Count == 0 ? null : aromas;
            }

            if (this.IsNumber)
            {
                return GetNumber(values.FirstOrDefault());
            }

            if (this.IsChoice)
            {
                return this.GetOption(values.FirstOrDefault());
            }

            return CellarValues.Text(string.Join(CellarValues.ListSeparator + " ", values.Select(GetLabel).Where(value => value != null)));
        }
    }
}
