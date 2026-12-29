using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record WineStatsModel(
        IReadOnlyList<string> GroupBy,
        bool Overlapping,
        string TimeZone,
        int PhaseYear,
        string Currency,
        IReadOnlyDictionary<string, object> Total,
        int GroupCount,
        IReadOnlyList<IReadOnlyDictionary<string, object>> Groups);
}
