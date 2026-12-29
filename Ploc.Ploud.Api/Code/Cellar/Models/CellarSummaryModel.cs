using System;

namespace Ploc.Ploud.Api
{
    public sealed record CellarSummaryModel(
        string Currency,
        DateTime TimeLastModified,
        long Size,
        CellarCountsModel Counts,
        CellarStatsModel Stats,
        LatestModel Latest);
}
