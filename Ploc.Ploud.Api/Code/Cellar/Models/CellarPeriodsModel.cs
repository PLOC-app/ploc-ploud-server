namespace Ploc.Ploud.Api
{
    public sealed record CellarPeriodsModel<T>(T Month, T LastMonth, T Year, T Last12Months);
}
