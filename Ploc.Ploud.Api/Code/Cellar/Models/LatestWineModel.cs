using System;

namespace Ploc.Ploud.Api
{
    public sealed record LatestWineModel(
        string Id,
        string Name,
        int? Vintage,
        LatestColorModel Color,
        ReferenceModel Country,
        ReferenceModel Region,
        ReferenceModel Appellation,
        ReferenceModel Classification,
        ReferenceModel BottleFormat,
        string Grapes,
        int Bottles,
        DateTime? TimeCreated);
}
