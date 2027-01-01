using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public static class WineAxes
    {
        private static readonly IReadOnlyDictionary<string, object> Phases = Enum.GetValues<WinePhase>().ToDictionary(GetPhaseName, phase => (object)phase);

        public static IReadOnlyList<StatsAxis> All { get; } = new[]
        {
            new StatsAxis
            {
                Name = "wine",
                GetKey = row => StatsAxis.GetReference(row.Wine.Identifier),
                ParseKey = value => value,
                GetLabelsAsync = StatsLabels.GetWinesAsync,
                HasNone = false
            },
            CreateReference<Country>("country", wine => wine.Country),
            CreateReference<Region>("region", wine => wine.Region),
            CreateReference<Appellation>("appellation", wine => wine.Appellation),
            CreateReference<Classification>("classification", wine => wine.Classification),
            new StatsAxis
            {
                Name = "color",
                Columns = new[] { "color" },
                GetKey = row => StatsAxis.GetReference(row.Wine.Color),
                ParseKey = value => value,
                GetLabelsAsync = StatsLabels.GetColorsAsync
            },
            new StatsAxis
            {
                Name = "vintage",
                Columns = new[] { "vintage" },
                GetKey = row => row.Wine.Vintage > 0 ? row.Wine.Vintage : null,
                ParseKey = value => StatsCalendar.ParseYear(value),
                GetLabelsAsync = StatsLabels.GetValuesAsync,
                IsOrdered = true
            },
            CreateReference<BottleFormat>("bottleFormat", wine => wine.BottleFormat),
            CreateReference<Owner>("owner", wine => wine.Owner),
            new StatsAxis
            {
                Name = "isFavorite",
                Columns = new[] { "favorite" },
                GetKey = row => row.IsWineMissing ? null : row.Wine.Favorite,
                ParseKey = value => value switch
                {
                    "true" => true,
                    "false" => false,
                    _ => null
                },
                GetLabelsAsync = StatsLabels.GetValuesAsync,
                HasNone = false
            },
            new StatsAxis
            {
                Name = "phase",
                Columns = new[] { "consumefrom", "consumeto", "apogeefrom", "apogeeto" },
                GetKey = row => row.Year == null ? null : WinePhases.Get(row.Wine, row.Year.Value),
                ParseKey = value => Phases.GetValueOrDefault(value),
                GetLabelsAsync = reader => Task.FromResult<Func<object, StatsLabel>>(key => new StatsLabel(GetPhaseName((WinePhase)key), null)),
                IsOrdered = true
            },
            new StatsAxis
            {
                Name = "grape",
                Columns = new[] { "composition" },
                GetKeys = row => StatsText.SplitGrapes(row.Wine.Grapes),
                ParseKey = StatsText.Parse,
                GetLabelsAsync = StatsLabels.GetTextsAsync
            },
            new StatsAxis
            {
                Name = "meal",
                Columns = new[] { "food" },
                GetKeys = row => CellarEnums.MealsOf(row.Wine.Meals),
                ParseKey = value => CellarEnums.ParseMeal(value) == null ? null : value,
                GetLabelsAsync = StatsLabels.GetTextsAsync
            },
            new StatsAxis
            {
                Name = "tag",
                Columns = new[] { "tags" },
                GetKeys = row => StatsText.Split(row.Wine.Tags),
                ParseKey = StatsText.Parse,
                GetLabelsAsync = StatsLabels.GetTextsAsync
            }
        };

        private static StatsAxis CreateReference<T>(string name, Func<Wine, string> getIdentifier) where T : PloudObject, new()
        {
            return StatsAxis.CreateReference<T>(name, row => getIdentifier(row.Wine), name.ToLowerInvariant());
        }

        private static string GetPhaseName(WinePhase phase)
        {
            return JsonNamingPolicy.CamelCase.ConvertName(phase.ToString());
        }
    }
}
