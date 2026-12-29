namespace Ploc.Ploud.Api
{
    public sealed record CellarStatsModel(
        string TimeZone,
        CellarWineStatsModel Wines,
        CellarRackStatsModel Racks,
        CellarPeriodsModel<CellarPurchasesModel> Purchases,
        CellarPeriodsModel<CellarConsumptionsModel> Consumptions,
        CellarPeriodsModel<CellarTastingNotesModel> TastingNotes);
}
