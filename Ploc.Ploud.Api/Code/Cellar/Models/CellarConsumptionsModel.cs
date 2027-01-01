using System;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record CellarConsumptionsModel(DateOnly From, DateOnly To, int Orders, double? Bottles, IReadOnlyList<OccasionBottlesModel> Occasions);
}
