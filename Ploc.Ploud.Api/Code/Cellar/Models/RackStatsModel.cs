using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record RackStatsModel(
        IReadOnlyList<string> GroupBy,
        bool Overlapping,
        string TimeZone,
        int PhaseYear,
        IReadOnlyDictionary<string, object> Total,
        int GroupCount,
        IReadOnlyList<IReadOnlyDictionary<string, object>> Groups);
}
