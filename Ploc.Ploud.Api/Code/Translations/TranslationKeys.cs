using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public static class TranslationKeys
    {
        private static readonly IReadOnlyDictionary<string, string> EnumKeys = CreateEnumKeys();

        public static string GetName(string key)
        {
            return EnumKeys.GetValueOrDefault(key) ?? key;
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
