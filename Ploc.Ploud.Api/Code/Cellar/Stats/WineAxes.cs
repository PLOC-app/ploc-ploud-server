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
                Columns = Array.Empty<string>(),
                GetKey = row => row.Wine.Identifier,
                ParseKey = value => value,
                GetLabelsAsync = GetWineLabelsAsync,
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
                GetKey = row => GetReference(row.Wine.Color),
                ParseKey = value => value,
                GetLabelsAsync = GetColorLabelsAsync
            },
            new StatsAxis
            {
                Name = "vintage",
                Columns = new[] { "vintage" },
                GetKey = row => row.Wine.Vintage > 0 ? row.Wine.Vintage : null,
                ParseKey = value => StatsCalendar.ParseYear(value),
                GetLabelsAsync = GetValueLabelsAsync,
                IsOrdered = true
            },
            CreateReference<BottleFormat>("bottleFormat", wine => wine.BottleFormat),
            CreateReference<Owner>("owner", wine => wine.Owner),
            new StatsAxis
            {
                Name = "isFavorite",
                Columns = new[] { "favorite" },
                GetKey = row => row.Wine.Favorite,
                ParseKey = value => value switch
                {
                    "true" => true,
                    "false" => false,
                    _ => null
                },
                GetLabelsAsync = GetValueLabelsAsync,
                HasNone = false
            },
            new StatsAxis
            {
                Name = "phase",
                Columns = new[] { "consumefrom", "consumeto", "apogeefrom", "apogeeto" },
                GetKey = row => WinePhases.Get(row.Wine, row.Year),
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
                GetLabelsAsync = GetTextLabelsAsync
            },
            new StatsAxis
            {
                Name = "meal",
                Columns = new[] { "food" },
                GetKeys = row => CellarEnums.MealsOf(row.Wine.Meals),
                ParseKey = value => CellarEnums.ParseMeal(value) == null ? null : value,
                GetLabelsAsync = GetTextLabelsAsync
            },
            new StatsAxis
            {
                Name = "tag",
                Columns = new[] { "tags" },
                GetKeys = row => StatsText.Split(row.Wine.Tags),
                ParseKey = StatsText.Parse,
                GetLabelsAsync = GetTextLabelsAsync
            }
        };

        private static StatsAxis CreateReference<T>(string name, Func<Wine, string> getIdentifier) where T : PloudObject, new()
        {
            return new StatsAxis
            {
                Name = name,
                Columns = new[] { name.ToLowerInvariant() },
                GetKey = row => GetReference(getIdentifier(row.Wine)),
                ParseKey = value => value,
                GetLabelsAsync = GetReferenceLabelsAsync<T>
            };
        }

        private static string GetReference(string identifier)
        {
            return string.IsNullOrEmpty(identifier) ? null : identifier;
        }

        private static string GetPhaseName(WinePhase phase)
        {
            return JsonNamingPolicy.CamelCase.ConvertName(phase.ToString());
        }

        private static Task<Func<object, StatsLabel>> GetValueLabelsAsync(ICellarReader reader)
        {
            return Task.FromResult<Func<object, StatsLabel>>(key => new StatsLabel(key, null));
        }

        private static Task<Func<object, StatsLabel>> GetTextLabelsAsync(ICellarReader reader)
        {
            return Task.FromResult<Func<object, StatsLabel>>(key => new StatsLabel(key.ToString(), key.ToString()));
        }

        private static async Task<Func<object, StatsLabel>> GetReferenceLabelsAsync<T>(ICellarReader reader) where T : PloudObject, new()
        {
            IReadOnlyDictionary<string, string> names = (await GetByIdentifierAsync<T>(reader, "name")).ToDictionary(item => item.Key, item => item.Value.Name, StringComparer.Ordinal);

            return key =>
            {
                ReferenceModel reference = ReferenceModel.From((string)key, names);

                return new StatsLabel(reference, reference.Name);
            };
        }

        private static async Task<Func<object, StatsLabel>> GetColorLabelsAsync(ICellarReader reader)
        {
            IReadOnlyDictionary<string, Color> colors = await GetColorsAsync(reader);

            return key =>
            {
                LatestColorModel color = LatestColorModel.From((string)key, colors);

                return new StatsLabel(color, color.Name);
            };
        }

        private static async Task<Func<object, StatsLabel>> GetWineLabelsAsync(ICellarReader reader)
        {
            IReadOnlyDictionary<string, Wine> wines = await GetByIdentifierAsync<Wine>(reader, "name", "vintage", "color");
            IReadOnlyDictionary<string, Color> colors = await GetColorsAsync(reader);

            return key =>
            {
                LatestWineReferenceModel wine = LatestWineReferenceModel.From((string)key, wines, colors);

                return new StatsLabel(wine, wine.Name);
            };
        }

        private static Task<IReadOnlyDictionary<string, Color>> GetColorsAsync(ICellarReader reader)
        {
            return GetByIdentifierAsync<Color>(reader, "name", "r", "g", "b", "oc");
        }

        private static async Task<IReadOnlyDictionary<string, T>> GetByIdentifierAsync<T>(ICellarReader reader, params string[] columns) where T : PloudObject, new()
        {
            return (await reader.GetPartialAsync<T>(columns)).ToDictionary(ploudObject => ploudObject.Identifier, StringComparer.Ordinal);
        }
    }
}
