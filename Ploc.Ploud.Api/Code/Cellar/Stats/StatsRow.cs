using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed record StatsRow(Wine Wine, int Year, int RackedBottles = 0);
}
