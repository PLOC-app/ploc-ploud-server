using System;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record StatsMeasure(string Name, Func<IReadOnlyCollection<StatsRow>, double?> Compute, Func<IReadOnlyCollection<StatsRow>, object> Describe = null)
    {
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
    }
}
