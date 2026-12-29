using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record StatsResult(IReadOnlyDictionary<string, object> Total, int GroupCount, IReadOnlyList<IReadOnlyDictionary<string, object>> Groups);
}
