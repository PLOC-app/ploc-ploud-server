using System;
using System.Collections.Generic;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public static class TastingNotesAxes
    {
        public static IReadOnlyList<StatsAxis> All { get; } = WineAxes.All.Concat(DateAxes.All).Concat(new[]
        {
            CreateValue("mood", row => CellarEnums.Mood(row.TastingNotes.Mood), CellarEnums.IsMood),
            CreateValue("source", row => CellarEnums.TastingNotesSource(row.TastingNotes.Source), CellarEnums.IsTastingNotesSource),
            CreateValue("template", row => CellarEnums.TastingNotesTemplate(row.TastingNotes.LocalTemplateIdentifier), CellarEnums.IsTastingNotesTemplate),
            new StatsAxis
            {
                Name = "tastingNoteVintage",
                GetKey = row => row.TastingNotes.Vintage > 0 ? row.TastingNotes.Vintage : null,
                ParseKey = value => StatsCalendar.ParseYear(value),
                GetLabelsAsync = StatsLabels.GetValuesAsync,
                IsOrdered = true
            },
            new StatsAxis
            {
                Name = "place",
                Columns = new[] { TastingNotesStats.FieldsColumn },
                GetKey = row => StatsText.Parse(row.TastingNotesFields.Place),
                ParseKey = StatsText.Parse,
                GetLabelsAsync = StatsLabels.GetTextsAsync,
                HasCommas = true
            },
            new StatsAxis
            {
                Name = "person",
                Columns = new[] { TastingNotesStats.FieldsColumn },
                GetKeys = row => StatsText.Split(row.TastingNotesFields.People),
                ParseKey = StatsText.Parse,
                GetLabelsAsync = StatsLabels.GetTextsAsync
            },
            new StatsAxis
            {
                Name = "tastingNoteMeal",
                Columns = new[] { TastingNotesStats.FieldsColumn },
                GetKeys = row => StatsText.Split(row.TastingNotesFields.Meals),
                ParseKey = StatsText.Parse,
                GetLabelsAsync = StatsLabels.GetTextsAsync
            },
            new StatsAxis
            {
                Name = "aroma",
                Columns = new[] { TastingNotesStats.FieldsColumn },
                GetKeys = row => StatsText.Distinct(row.TastingNotesFields.Sheet?.Nose?.Aromas.Select(aroma => aroma.Name) ?? Array.Empty<string>()),
                ParseKey = StatsText.Parse,
                GetLabelsAsync = StatsLabels.GetTextsAsync,
                HasCommas = true
            }
        }).ToList();

        private static StatsAxis CreateValue(string name, Func<StatsRow, string> getValue, Func<string, bool> isValue)
        {
            return new StatsAxis
            {
                Name = name,
                GetKey = getValue,
                ParseKey = value => isValue(value) ? value : null,
                GetLabelsAsync = StatsLabels.GetTextsAsync
            };
        }
    }
}
