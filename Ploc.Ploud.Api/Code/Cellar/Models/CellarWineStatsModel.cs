namespace Ploc.Ploud.Api
{
    public sealed record CellarWineStatsModel(int Count, double? Bottles, double? Unracked, double? Value, double? PricedBottles, CellarPhasesModel Phases);
}
