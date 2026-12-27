using System;

namespace Ploc.Ploud.Api
{
    public sealed record WineOrderModel(string Id, DateTime? Date, int Purchased, int Consumed, float? UnitPrice, string Currency, string Occasion, ReferenceModel Vendor);
}
