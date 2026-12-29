using System;

namespace Ploc.Ploud.Api
{
    public sealed record LatestOrderModel(
        string Id,
        DateTime? Date,
        int Purchases,
        int Consumptions,
        float? UnitPrice,
        double? Amount,
        string Currency,
        string Occasion,
        string Comments,
        LatestWineReferenceModel Wine);
}
