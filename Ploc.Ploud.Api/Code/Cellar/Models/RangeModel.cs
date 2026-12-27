namespace Ploc.Ploud.Api
{
    public sealed record RangeModel<T>(T? From, T? To) where T : struct
    {
        public static RangeModel<T> Create(T? from, T? to)
        {
            return from == null && to == null ? null : new RangeModel<T>(from, to);
        }
    }
}
