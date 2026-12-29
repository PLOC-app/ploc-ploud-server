using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public sealed record RackIntervalModel(string Type, int Value)
    {
        public static IReadOnlyList<RackIntervalModel> Parse(string value)
        {
            List<RackIntervalModel> intervals = new List<RackIntervalModel>();

            foreach (string interval in (value ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = interval.Split('-');

                if (parts.Length == 2
                    && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int position)
                    && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int type))
                {
                    intervals.Add(new RackIntervalModel(CellarEnums.RackInterval((RackIntervalType)type), position));
                }
            }

            return intervals;
        }

        public static string Format(IEnumerable<RackIntervalModel> intervals)
        {
            return CellarValues.Text(string.Concat(intervals.Select(interval => string.Create(CultureInfo.InvariantCulture, $"{interval.Value}-{(int)CellarEnums.ParseRackInterval(interval.Type).Value};"))));
        }
    }
}
