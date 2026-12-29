namespace Ploc.Ploud.Api
{
    public sealed record CellarPeriodsModel<T>(T Month, T Year, T Last12Months);
}
