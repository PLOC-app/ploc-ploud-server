using System;
using System.Collections.Generic;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public sealed record StatsMeasure(string Name, Func<IReadOnlyCollection<StatsRow>, double?> Compute, Func<IReadOnlyCollection<StatsRow>, object> Describe = null)
    {
        public static StatsMeasure LastDate { get; } = new StatsMeasure("lastDate", rows => GetLastDate(rows)?.Ticks, rows => GetLastDate(rows));

        public Func<StatsRequest, bool> IsAvailable { get; init; } = request => true;

        public bool IsSortable
        {
            get
            {
                return this.Compute != null;
            }
        }

        public object GetValue(IReadOnlyCollection<StatsRow> rows)
        {
            return this.Describe == null ? this.Compute(rows) : this.Describe(rows);
        }

        private static DateTime? GetLastDate(IReadOnlyCollection<StatsRow> rows)
        {
            return rows.Max(row => row.Date);
        }
    }
}
