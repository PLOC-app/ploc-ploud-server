using System;
using System.Globalization;

namespace Ploc.Ploud.Api
{
    public sealed class StatsCalendar
    {
        private const int MaxYear = 9999;

        private readonly TimeProvider timeProvider;
        private int? phaseYear;

        public StatsCalendar(TimeProvider timeProvider)
        {
            this.timeProvider = timeProvider;
        }

        public TimeZoneInfo TimeZone { get; private set; } = TimeZoneInfo.Utc;

        public DateOnly Today
        {
            get
            {
                return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(this.timeProvider.GetUtcNow(), this.TimeZone).DateTime);
            }
        }

        public int PhaseYear
        {
            get
            {
                return this.phaseYear ?? this.Today.Year;
            }
        }

        public static int? ParseYear(string value)
        {
            return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int year) && year > 0 && year <= MaxYear ? year : null;
        }

        public DateTime? GetLocalDate(DateTime value)
        {
            DateTime? date = CellarValues.Date(value);

            return date == null ? null : TimeZoneInfo.ConvertTimeFromUtc(date.Value, this.TimeZone);
        }

        public bool TryRead(string name, string value)
        {
            switch (name)
            {
                case StatsParameters.TimeZone:
                    this.TimeZone = !string.IsNullOrWhiteSpace(value) && TimeZoneInfo.TryFindSystemTimeZoneById(value, out TimeZoneInfo timeZone) && timeZone.HasIanaId
                        ? timeZone
                        : throw new CellarRequestException(CellarErrors.InvalidParameter, name);

                    return true;
                case StatsParameters.PhaseYear:
                    this.phaseYear = ParseYear(value) ?? throw new CellarRequestException(CellarErrors.InvalidParameter, name);

                    return true;
                default:
                    return false;
            }
        }
    }
}
