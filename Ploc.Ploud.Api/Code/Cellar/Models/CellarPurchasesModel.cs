using System;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed record CellarPurchasesModel(DateOnly From, DateOnly To, int Orders, double? Bottles, IReadOnlyList<SpentModel> Spent);
}
