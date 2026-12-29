using System;

namespace Ploc.Ploud.Api
{
    public sealed record CellarConsumptionsModel(DateOnly From, DateOnly To, int Orders, double? Bottles);
}
