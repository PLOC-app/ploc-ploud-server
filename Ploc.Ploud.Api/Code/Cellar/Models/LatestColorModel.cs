using Ploc.Ploud.Library;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record LatestColorModel(string Id, string Name, string Hex, string OcValue)
    {
        public static LatestColorModel From(string identifier, IReadOnlyDictionary<string, Color> colors)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                return null;
            }

            return colors.TryGetValue(identifier, out Color color)
                ? new LatestColorModel(identifier, CellarValues.Text(color.Name), CellarValues.Color(color.Red, color.Green, color.Blue), CellarEnums.ColorFamily(color.OcColor))
                : new LatestColorModel(identifier, null, null, null);
        }
    }
}
