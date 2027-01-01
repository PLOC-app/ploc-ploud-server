using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public static class CellarEnums
    {
        public const int ImageDocumentType = 5;

        public const int AnyColorFamily = 255;

        public const int MiscColorFamily = 5;

        private const string CustomTemplatePrefix = "PLOUD-";

        private static readonly IReadOnlyDictionary<int, string> InventoryModes = new Dictionary<int, string>
        {
            [0] = "automatic",
            [1] = "manual"
        };

        private static readonly IReadOnlyDictionary<Meals, string> MealNames = new Dictionary<Meals, string>
        {
            [Meals.Aperitif] = "aperitif",
            [Meals.Soup] = "soup",
            [Meals.Entry] = "starter",
            [Meals.PorkButchery] = "charcuterie",
            [Meals.SeaFood] = "seafood",
            [Meals.Fish] = "fish",
            [Meals.WhiteMeat] = "whiteMeat",
            [Meals.Game] = "game",
            [Meals.Poultry] = "poultry",
            [Meals.RedMeat] = "redMeat",
            [Meals.DishAndVegetable] = "dishesAndVegetables",
            [Meals.Cheese] = "cheese",
            [Meals.Dessert] = "dessert",
            [Meals.Spicy] = "spicy"
        };

        private static readonly IReadOnlyDictionary<OccasionType, string> Occasions = new Dictionary<OccasionType, string>
        {
            [OccasionType.Enjoy] = "enjoy",
            [OccasionType.Party] = "party",
            [OccasionType.Gift] = "gift",
            [OccasionType.Sale] = "sale",
            [OccasionType.Lost] = "beurk",
            [OccasionType.VINdredi] = "vindredi",
            [OccasionType.Because] = "because",
            [OccasionType.Inventory] = "inventory",
            [OccasionType.EphemeralCovid] = "ephemeralCovid"
        };

        private static readonly IReadOnlyDictionary<MoodType, string> Moods = new Dictionary<MoodType, string>
        {
            [MoodType.Nasty] = "nasty",
            [MoodType.Blah] = "blah",
            [MoodType.Angry] = "angry",
            [MoodType.Banal] = "banal",
            [MoodType.Surprised] = "surprised",
            [MoodType.Happy] = "happy",
            [MoodType.SuperStar] = "love"
        };

        private static readonly IReadOnlyDictionary<int, string> TastingNotesSources = new Dictionary<int, string>
        {
            [1] = "me",
            [2] = "professional",
            [4] = "winery",
            [16] = "plocr",
            [32] = "paid"
        };

        private static readonly IReadOnlyDictionary<RackItemType, string> RackItemShapes = new Dictionary<RackItemType, string>
        {
            [RackItemType.Round] = "round",
            [RackItemType.Square] = "square",
            [RackItemType.Hexagon] = "hexagon",
            [RackItemType.Box] = "box",
            [RackItemType.Custom] = "custom"
        };

        private static readonly IReadOnlyDictionary<RackItemDisplayType, string> RackItemDisplays = new Dictionary<RackItemDisplayType, string>
        {
            [RackItemDisplayType.Default] = "default",
            [RackItemDisplayType.Small] = "small",
            [RackItemDisplayType.Large] = "large"
        };

        private static readonly IReadOnlyDictionary<RackItemContentAlignment, string> RackItemAlignments = new Dictionary<RackItemContentAlignment, string>
        {
            [RackItemContentAlignment.TopLeft] = "topLeft",
            [RackItemContentAlignment.TopCenter] = "topCenter",
            [RackItemContentAlignment.TopRight] = "topRight",
            [RackItemContentAlignment.MiddleLeft] = "middleLeft",
            [RackItemContentAlignment.MiddleCenter] = "middleCenter",
            [RackItemContentAlignment.MiddleRight] = "middleRight",
            [RackItemContentAlignment.BottomLeft] = "bottomLeft",
            [RackItemContentAlignment.BottomCenter] = "bottomCenter",
            [RackItemContentAlignment.BottomRight] = "bottomRight"
        };

        private static readonly IReadOnlyDictionary<RackLegendType, string> RackLegends = new Dictionary<RackLegendType, string>
        {
            [RackLegendType.None] = "none",
            [default] = "none",
            [RackLegendType.BothLetter] = "bothLetter",
            [RackLegendType.BothNumeric] = "bothNumeric",
            [RackLegendType.LetterOnXNumericOnY] = "xLetterYNumber",
            [RackLegendType.NumericOnXLetterOnY] = "xNumberYLetter"
        };

        private static readonly IReadOnlyDictionary<RackNamingType, string> RackNamings = new Dictionary<RackNamingType, string>
        {
            [RackNamingType.Default] = "default",
            [RackNamingType.ReverseX] = "reverseX",
            [RackNamingType.ReverseY] = "reverseY",
            [RackNamingType.ReverseXY] = "reverseXY"
        };

        private static readonly IReadOnlyDictionary<RackIntervalType, string> RackIntervalTypes = new Dictionary<RackIntervalType, string>
        {
            [RackIntervalType.Row] = "row",
            [RackIntervalType.Column] = "column"
        };

        private static readonly IReadOnlyDictionary<int, string> ColorFamilies = new Dictionary<int, string>
        {
            [0] = "red",
            [1] = "white",
            [2] = "rose",
            [3] = "champagne",
            [MiscColorFamily] = "misc",
            [6] = "sweet"
        };

        private static readonly IReadOnlyDictionary<string, string> TastingNotesTemplates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["PLOC-010"] = "simple",
            ["PLOC-001"] = "expert",
            ["LAP-001"] = "whisky"
        };

        private static readonly IReadOnlyDictionary<int, string> DocumentTypes = new Dictionary<int, string>
        {
            [1] = "word",
            [2] = "excel",
            [3] = "pdf",
            [4] = "powerPoint",
            [ImageDocumentType] = "image",
            [6] = "rtf",
            [7] = "movie",
            [8] = "html",
            [9] = "text",
            [10] = "sound",
            [11] = "zip",
            [12] = "folder"
        };

        private static readonly IReadOnlyDictionary<DocumentUsage, string> DocumentUsages = new Dictionary<DocumentUsage, string>
        {
            [DocumentUsage.Image] = "image",
            [DocumentUsage.CoverImage] = "coverImage"
        };

        public static int? ParseInventoryMode(string name)
        {
            return Find(InventoryModes, name);
        }

        public static OccasionType? ParseOccasion(string name)
        {
            return Find(Occasions, name);
        }

        public static Meals? ParseMeal(string name)
        {
            return Find(MealNames, name);
        }

        public static RackItemType? ParseRackItemShape(string name)
        {
            return Find(RackItemShapes, name);
        }

        public static RackItemDisplayType? ParseRackItemDisplay(string name)
        {
            return Find(RackItemDisplays, name);
        }

        public static RackItemContentAlignment? ParseRackItemAlignment(string name)
        {
            return Find(RackItemAlignments, name);
        }

        public static RackLegendType? ParseRackLegend(string name)
        {
            return Find(RackLegends, name);
        }

        public static RackNamingType? ParseRackNaming(string name)
        {
            return Find(RackNamings, name);
        }

        public static RackIntervalType? ParseRackInterval(string name)
        {
            return Find(RackIntervalTypes, name);
        }

        public static DocumentUsage? ParseDocumentUsage(string name)
        {
            return Find(DocumentUsages, name);
        }

        public static int? ParseColorFamily(string name)
        {
            return Find(ColorFamilies, name);
        }

        public static MoodType? ParseMood(string name)
        {
            return Find(Moods, name);
        }

        public static int? ParseTastingNotesSource(string name)
        {
            return Find(TastingNotesSources, name);
        }

        public static bool IsMood(string name)
        {
            return Moods.Values.Contains(name);
        }

        public static bool IsTastingNotesSource(string name)
        {
            return TastingNotesSources.Values.Contains(name);
        }

        public static bool IsTastingNotesTemplate(string name)
        {
            return IsKnownTastingNotesTemplate(name) || Api.TastingNotesTemplate.IsName(name);
        }

        public static bool IsKnownTastingNotesTemplate(string name)
        {
            return TastingNotesTemplates.Values.Contains(name);
        }

        public static string InventoryMode(int value)
        {
            return InventoryModes.GetValueOrDefault(value);
        }

        public static string Occasion(OccasionType value)
        {
            return Occasions.GetValueOrDefault(value);
        }

        public static string Mood(MoodType value)
        {
            return Moods.GetValueOrDefault(value);
        }

        public static string TastingNotesSource(int value)
        {
            return TastingNotesSources.GetValueOrDefault(value);
        }

        public static string RackItemShape(RackItemType value)
        {
            return RackItemShapes.GetValueOrDefault(value);
        }

        public static string RackItemDisplay(RackItemDisplayType value)
        {
            return RackItemDisplays.GetValueOrDefault(value);
        }

        public static string RackItemAlignment(RackItemContentAlignment value)
        {
            return RackItemAlignments.GetValueOrDefault(value);
        }

        public static string RackLegend(RackLegendType value)
        {
            return RackLegends.GetValueOrDefault(value);
        }

        public static string RackNaming(RackNamingType value)
        {
            return RackNamings.GetValueOrDefault(value);
        }

        public static string RackInterval(RackIntervalType value)
        {
            return RackIntervalTypes.GetValueOrDefault(value);
        }

        public static string ColorFamily(int value)
        {
            return ColorFamilies.GetValueOrDefault(value);
        }

        public static string TastingNotesTemplate(string value)
        {
            string identifier = value ?? string.Empty;

            if (TastingNotesTemplates.TryGetValue(identifier, out string name))
            {
                return name;
            }

            string customName = identifier.StartsWith(CustomTemplatePrefix, StringComparison.Ordinal) ? identifier.Substring(CustomTemplatePrefix.Length) : null;

            return Api.TastingNotesTemplate.IsName(customName) ? customName : null;
        }

        public static string TastingNotesTemplateIdentifier(string name)
        {
            return TastingNotesTemplates.FirstOrDefault(template => template.Value == name).Key ?? string.Concat(CustomTemplatePrefix, name);
        }

        public static string DocumentType(int value)
        {
            return DocumentTypes.GetValueOrDefault(value);
        }

        public static IReadOnlyList<string> MealsOf(Meals value)
        {
            return MealNames.Where(meal => value.HasFlag(meal.Key)).Select(meal => meal.Value).ToList();
        }

        private static T? Find<T>(IReadOnlyDictionary<T, string> names, string name) where T : struct
        {
            foreach (KeyValuePair<T, string> entry in names)
            {
                if (entry.Value == name)
                {
                    return entry.Key;
                }
            }

            return null;
        }
    }
}
