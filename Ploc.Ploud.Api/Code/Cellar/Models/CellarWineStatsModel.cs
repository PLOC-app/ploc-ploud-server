namespace Ploc.Ploud.Api
{
    public sealed record CellarWineStatsModel(int Count, double? Bottles, double? Unracked, double? EstimateValue, double? EstimatedBottles, CellarPhasesModel Phases);
}
