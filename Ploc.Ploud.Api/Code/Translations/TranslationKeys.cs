using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public static class TranslationKeys
    {
        private static readonly IReadOnlyDictionary<string, string> TastingNotesPaths = new Dictionary<string, string>
        {
            ["tsintensity"] = "visual.intensity",
            ["tslimpidity"] = "visual.limpidity",
            ["tsshine"] = "visual.brightness",
            ["tsfluidity"] = "visual.fluidity",
            ["tsfeeling"] = "nose.impression",
            ["tsintensityv"] = "nose.intensity",
            ["tsattaque"] = "mouth.attack",
            ["tssugar"] = "mouth.sugar",
            ["tsalcohol"] = "mouth.alcohol",
            ["tsacidity"] = "mouth.acidity",
            ["tstannin"] = "mouth.tannins",
            ["tssalty"] = "mouth.saltiness",
            ["tspersistence"] = "mouth.persistence"
        };

        private static readonly IReadOnlyDictionary<string, string> EnumKeys = CreateEnumKeys();

        public static string GetName(string key)
        {
            return EnumKeys.GetValueOrDefault(key) ?? GetTastingNotesName(key) ?? key;
        }

        private static string GetTastingNotesName(string key)
        {
            return TastingNotesPaths
                .Where(path => key.StartsWith(path.Key, StringComparison.Ordinal))
                .Select(path => (Path: path.Value, Name: TastingNotesOptions.GetName(path.Key, key)))
                .Where(option => option.Name != null)
                .Select(option => string.Concat("tastingNotes.", option.Path, ".", option.Name))
                .FirstOrDefault();
        }

        private static IReadOnlyDictionary<string, string> CreateEnumKeys()
        {
            Dictionary<string, string> keys = new Dictionary<string, string>();

            foreach (OccasionType occasion in Enum.GetValues<OccasionType>())
            {
                if (CellarEnums.Occasion(occasion) is string name)
                {
                    keys.Add(string.Concat("occasion", (int)occasion), string.Concat("order.occasion.", name));
                }
            }

            foreach (Meals meal in Enum.GetValues<Meals>())
            {
                if (CellarEnums.MealsOf(meal) is [string name])
                {
                    keys.Add(string.Concat("foodtype", (int)meal), string.Concat("wine.meals.", name));
                }
            }

            return keys;
        }
    }
}
