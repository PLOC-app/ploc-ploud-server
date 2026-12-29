using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public static class StatsLabels
    {
        public static Task<Func<object, StatsLabel>> GetValuesAsync(ICellarReader reader)
        {
            return Task.FromResult<Func<object, StatsLabel>>(key => new StatsLabel(key, null));
        }

        public static Task<Func<object, StatsLabel>> GetTextsAsync(ICellarReader reader)
        {
            return Task.FromResult<Func<object, StatsLabel>>(key => new StatsLabel(key.ToString(), key.ToString()));
        }

        public static async Task<Func<object, StatsLabel>> GetReferencesAsync<T>(ICellarReader reader) where T : PloudObject, new()
        {
            IReadOnlyDictionary<string, string> names = (await LoadAsync<T>(reader, "name")).ToDictionary(item => item.Key, item => item.Value.Name, StringComparer.Ordinal);

            return key =>
            {
                ReferenceModel reference = ReferenceModel.From((string)key, names);

                return new StatsLabel(reference, reference.Name);
            };
        }

        public static async Task<Func<object, StatsLabel>> GetColorsAsync(ICellarReader reader)
        {
            IReadOnlyDictionary<string, Color> colors = await LoadColorsAsync(reader);

            return key =>
            {
                LatestColorModel color = LatestColorModel.From((string)key, colors);

                return new StatsLabel(color, color.Name);
            };
        }

        public static async Task<Func<object, StatsLabel>> GetWinesAsync(ICellarReader reader)
        {
            IReadOnlyDictionary<string, Wine> wines = await LoadAsync<Wine>(reader, "name", "vintage", "color");
            IReadOnlyDictionary<string, Color> colors = await LoadColorsAsync(reader);

            return key =>
            {
                LatestWineReferenceModel wine = LatestWineReferenceModel.From((string)key, wines, colors);

                return new StatsLabel(wine, wine.Name);
            };
        }

        private static Task<IReadOnlyDictionary<string, Color>> LoadColorsAsync(ICellarReader reader)
        {
            return LoadAsync<Color>(reader, "name", "r", "g", "b", "oc");
        }

        private static async Task<IReadOnlyDictionary<string, T>> LoadAsync<T>(ICellarReader reader, params string[] columns) where T : PloudObject, new()
        {
            return (await reader.GetPartialAsync<T>(columns)).ToDictionary(ploudObject => ploudObject.Identifier, StringComparer.Ordinal);
        }
    }
}
