using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ploc.Ploud.Api
{
    public static class DateAxes
    {
        private const string MonthFormat = "yyyy-MM";

        public static IReadOnlyList<StatsAxis> All { get; } = new[]
        {
            new StatsAxis
            {
                Name = "year",
                GetKey = row => row.LocalDate?.Year,
                ParseKey = value => StatsCalendar.ParseYear(value),
                GetLabelsAsync = StatsLabels.GetValuesAsync,
                IsOrdered = true
            },
            new StatsAxis
            {
                Name = "month",
                GetKey = row => row.LocalDate?.ToString(MonthFormat, CultureInfo.InvariantCulture),
                ParseKey = value => DateTime.TryParseExact(value, MonthFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ? value : null,
                GetLabelsAsync = StatsLabels.GetValuesAsync,
                IsOrdered = true
            }
        };
    }
}
