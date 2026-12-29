namespace Ploc.Ploud.Api
{
    public sealed record StatsSlot(string Rack, string Tags, bool IsOccupied, long Capacity, long Free);
}
