using Ploc.Ploud.Library;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record LatestWineReferenceModel(string Id, string Name, int? Vintage, LatestColorModel Color)
    {
        public static LatestWineReferenceModel From(string identifier, IReadOnlyDictionary<string, Wine> wines, IReadOnlyDictionary<string, Color> colors)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                return null;
            }

            return wines.TryGetValue(identifier, out Wine wine)
                ? new LatestWineReferenceModel(identifier, CellarValues.Text(wine.Name), CellarValues.Number(wine.Vintage), LatestColorModel.From(wine.Color, colors))
                : new LatestWineReferenceModel(identifier, null, null, null);
        }
    }
}
