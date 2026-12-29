namespace Ploc.Ploud.Api
{
    public sealed record StatsSlot(string RackItem, string Rack, string Tags, bool IsOccupied, long Capacity, long Free);
}
