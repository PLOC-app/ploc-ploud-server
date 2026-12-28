using System;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record CellarSummaryModel(
        string Currency,
        DateTime TimeLastModified,
        long Size,
        CellarCountsModel Counts,
        IReadOnlyList<LatestWineModel> LatestWines,
        IReadOnlyList<LatestTastingNotesModel> LatestTastingNotes);
}
