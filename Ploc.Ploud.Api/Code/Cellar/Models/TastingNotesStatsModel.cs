using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record TastingNotesStatsModel(
        IReadOnlyList<string> GroupBy,
        bool Overlapping,
        string TimeZone,
        IReadOnlyDictionary<string, object> Total,
        int GroupCount,
        IReadOnlyList<IReadOnlyDictionary<string, object>> Groups);
}
