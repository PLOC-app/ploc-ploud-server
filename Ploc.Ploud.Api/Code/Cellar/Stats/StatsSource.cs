using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record StatsSource(IReadOnlyList<StatsAxis> Axes, IReadOnlyList<StatsMeasure> Measures, StatsMeasure MainMeasure, IReadOnlySet<string> Parameters);
}
