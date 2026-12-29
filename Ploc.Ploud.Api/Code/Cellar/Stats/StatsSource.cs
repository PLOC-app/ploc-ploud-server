using System.Collections.Generic;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public sealed record StatsSource(IReadOnlyList<StatsAxis> Axes, IReadOnlyList<StatsMeasure> Measures, StatsMeasure MainMeasure, IReadOnlySet<string> Parameters)
    {
        public double? Compute(string name, IReadOnlyCollection<StatsRow> rows)
        {
            return this.Measures.First(measure => measure.Name == name).Compute(rows);
        }
    }
}
