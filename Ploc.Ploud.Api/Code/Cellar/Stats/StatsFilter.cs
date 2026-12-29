using System;
using System.Collections.Generic;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public sealed class StatsFilter
    {
        private const string NoneValue = "none";

        private readonly HashSet<object> keys;

        private StatsFilter(StatsAxis axis, HashSet<object> keys)
        {
            this.Axis = axis;
            this.keys = keys;
        }

        public StatsAxis Axis { get; }

        public static StatsFilter Parse(StatsAxis axis, string value)
        {
            HashSet<object> keys = new HashSet<object>();

            foreach (string item in axis.HasCommas ? new[] { value } : (value ?? string.Empty).Split(','))
            {
                bool isNone = axis.HasNone && item == NoneValue;
                object key = isNone || string.IsNullOrWhiteSpace(item) ? null : axis.ParseKey(item);

                if (key == null && !isNone)
                {
                    return null;
                }

                keys.Add(key);
            }

            return new StatsFilter(axis, keys);
        }

        public static StatsFilter Read(IReadOnlyList<StatsAxis> axes, string name, string value)
        {
            StatsAxis axis = axes.FirstOrDefault(axis => axis.Name == name);

            return axis == null ? null : Parse(axis, value) ?? throw new CellarRequestException(CellarErrors.InvalidParameter, name);
        }

        public bool IsMatch(StatsRow row)
        {
            return this.Axis.Read(row).Any(this.Contains);
        }

        public bool Contains(object key)
        {
            return this.keys.Contains(key);
        }
    }
}
