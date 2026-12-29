using Ploc.Ploud.Library;
using System.Collections.Generic;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public static class RackAxes
    {
        public static IReadOnlyList<StatsAxis> All { get; } = WineAxes.All.Concat(new[]
        {
            StatsAxis.CreateReference<Rack>("rack", row => row.Slot.Rack),
            new StatsAxis
            {
                Name = "rackItemTag",
                GetKeys = row => StatsText.Split(row.Slot.Tags),
                ParseKey = StatsText.Parse,
                GetLabelsAsync = StatsLabels.GetTextsAsync
            }
        }).ToList();
    }
}
