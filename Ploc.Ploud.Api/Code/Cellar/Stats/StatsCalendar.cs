using System;
using System.Globalization;

namespace Ploc.Ploud.Api
{
    public sealed class StatsCalendar
    {
        private const string TimeZoneParameter = "timeZone";

        private const string PhaseYearParameter = "phaseYear";

        private const int MaxYear = 9999;

        private readonly TimeProvider timeProvider;
        private int? phaseYear;

        public StatsCalendar(TimeProvider timeProvider)
        {
            this.timeProvider = timeProvider;
        }

        public TimeZoneInfo TimeZone { get; private set; } = TimeZoneInfo.Utc;

        public int PhaseYear
        {
            get
            {
                return this.phaseYear ?? TimeZoneInfo.ConvertTime(this.timeProvider.GetUtcNow(), this.TimeZone).Year;
            }
        }

        public static int? ParseYear(string value)
        {
            return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int year) && year > 0 && year <= MaxYear ? year : null;
        }

        public bool TryRead(string name, string value)
        {
            switch (name)
            {
                case TimeZoneParameter:
                    this.TimeZone = !string.IsNullOrWhiteSpace(value) && TimeZoneInfo.TryFindSystemTimeZoneById(value, out TimeZoneInfo timeZone) && timeZone.HasIanaId
                        ? timeZone
                        : throw new CellarRequestException(CellarErrors.InvalidParameter, name);

                    return true;
                case PhaseYearParameter:
                    this.phaseYear = ParseYear(value) ?? throw new CellarRequestException(CellarErrors.InvalidParameter, name);

                    return true;
                default:
                    return false;
            }
        }
    }
}
