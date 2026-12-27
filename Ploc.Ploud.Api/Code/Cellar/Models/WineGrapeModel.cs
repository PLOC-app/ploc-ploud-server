using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ploc.Ploud.Api
{
    public sealed partial record WineGrapeModel(string Name, double? Percentage)
    {
        private const double FullPercentage = 100;

        public static IReadOnlyList<WineGrapeModel> Parse(string value)
        {
            List<WineGrapeModel> grapes = Separator().Split(value ?? string.Empty)
                .Select(grape => grape.Trim())
                .Where(grape => grape.Length > 0)
                .Select(ParseGrape)
                .ToList();

            return grapes.Count == 1 && grapes[0].Percentage == null
                ? new[] { grapes[0] with { Percentage = FullPercentage } }
                : grapes;
        }

        private static WineGrapeModel ParseGrape(string value)
        {
            Match match = Composition().Match(value);

            if (!match.Success)
            {
                return new WineGrapeModel(value, null);
            }

            double percentage = double.Parse(match.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture);

            return new WineGrapeModel(match.Groups[2].Value, CellarValues.Number(percentage));
        }

        [GeneratedRegex(@"(?<![0-9]),|,(?![0-9])")]
        private static partial Regex Separator();

        [GeneratedRegex(@"^([0-9]{1,3}(?:[.,][0-9]+)?)\s*%\s*(.+)$")]
        private static partial Regex Composition();
    }
}
