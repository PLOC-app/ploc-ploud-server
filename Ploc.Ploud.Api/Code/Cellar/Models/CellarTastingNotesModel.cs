using System;

namespace Ploc.Ploud.Api
{
    public sealed record CellarTastingNotesModel(DateOnly From, DateOnly To, int Count, double? Rated, double? AverageNote);
}
