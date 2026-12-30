using System;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public static class TastingNotesKeys
    {
        public const string Date = "tsdate";

        public const string Place = "tsplace";

        public const string Color = "tscolor";

        private const int TextType = TastingNotesField.TextType;

        private const int SystemType = TastingNotesField.SystemType;

        private static readonly HashSet<string> Sections = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "tsintroduction", "tsvisual", "tsnose", "tsstuffy", "tsending"
        };

        private static readonly Dictionary<string, int> Fields = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            [Date] = SystemType | TastingNotesField.DateType,
            [Place] = SystemType | TextType | TastingNotesField.PlaceType,
            ["tspeople"] = TastingNotesField.PrivateType | TextType | TastingNotesField.PeopleType,
            ["tsmeals"] = TextType | TastingNotesField.MealsType,
            [Color] = SystemType | TastingNotesField.ColorType,
            ["tswhiskycolor"] = SystemType | TastingNotesField.ColorType,
            ["tscomments"] = SystemType | TextType | TastingNotesField.CommentsType,
            ["tscarafage"] = TastingNotesField.CarafageType,
            ["tsservice"] = TastingNotesField.ServiceType,
            ["tswhiskytype"] = TextType,
            ["tsaromas"] = SystemType | TastingNotesField.AromasType,
            ["tswhiskyaromas"] = SystemType | TastingNotesField.AromasType,
            ["tscaudalie"] = TastingNotesField.CaudalieType,
            ["tsintensity"] = TastingNotesField.SliderType,
            ["tslimpidity"] = TastingNotesField.DropDownType,
            ["tsshine"] = TastingNotesField.DropDownType,
            ["tsfluidity"] = TastingNotesField.DropDownType,
            ["tsfeeling"] = TastingNotesField.DropDownType,
            ["tsintensityv"] = TastingNotesField.DropDownType,
            ["tsattaque"] = TastingNotesField.DropDownType,
            ["tssugar"] = TastingNotesField.DropDownType,
            ["tsalcohol"] = TastingNotesField.DropDownType,
            ["tsacidity"] = TastingNotesField.DropDownType,
            ["tstannin"] = TastingNotesField.DropDownType,
            ["tssalty"] = TastingNotesField.DropDownType,
            ["tspersistence"] = TastingNotesField.DropDownType
        };

        public static string Find(string key)
        {
            return key != null && (Sections.TryGetValue(key, out _) || Fields.ContainsKey(key)) ? key.ToLowerInvariant() : null;
        }

        public static bool IsSection(string key)
        {
            return Sections.TryGetValue(key, out string name) && name == key;
        }

        public static int? GetType(string key)
        {
            return Find(key) == key && Fields.TryGetValue(key, out int type) ? type : null;
        }
    }
}
