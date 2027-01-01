using System;

namespace Ploc.Ploud.Api
{
    public sealed record WineOrderModel(
        string Id,
        DateTime? Date,
        int Purchases,
        int Consumptions,
        float? UnitPrice,
        double? Amount,
        string Currency,
        string Occasion,
        ReferenceModel Vendor,
        string Comments,
        long Timestamp);
}
