using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class StatsAxis
    {
        public string Name { get; init; }

        public IReadOnlyList<string> Columns { get; init; }

        public Func<StatsRow, object> GetKey { get; init; }

        public Func<string, object> ParseKey { get; init; }

        public Func<ICellarReader, Task<Func<object, StatsLabel>>> GetLabelsAsync { get; init; }

        public bool IsOrdered { get; init; }

        public bool HasNone { get; init; } = true;
    }
}
