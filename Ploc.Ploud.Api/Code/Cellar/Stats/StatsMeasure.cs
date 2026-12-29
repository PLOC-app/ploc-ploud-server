using System;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record StatsMeasure(string Name, Func<IReadOnlyCollection<StatsRow>, double?> Compute);
}
