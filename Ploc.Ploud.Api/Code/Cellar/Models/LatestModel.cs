using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record LatestModel(
        IReadOnlyList<LatestWineModel> Wines,
        IReadOnlyList<LatestOrderModel> Orders,
        IReadOnlyList<LatestTastingNotesModel> TastingNotes);
}
