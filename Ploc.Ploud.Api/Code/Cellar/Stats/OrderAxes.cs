using Ploc.Ploud.Library;
using System.Collections.Generic;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public static class OrderAxes
    {
        public static IReadOnlyList<StatsAxis> All { get; } = WineAxes.All.Concat(DateAxes.All).Concat(new[]
        {
            new StatsAxis
            {
                Name = "occasion",
                GetKey = row => CellarEnums.Occasion(row.Order.Occasion),
                ParseKey = value => CellarEnums.ParseOccasion(value) == null ? null : value,
                GetLabelsAsync = StatsLabels.GetTextsAsync
            },
            StatsAxis.CreateReference<Vendor>("vendor", row => row.Order.Vendor)
        }).ToList();
    }
}
