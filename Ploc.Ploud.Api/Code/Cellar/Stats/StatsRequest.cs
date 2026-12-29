using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public sealed class StatsRequest
    {
        private const int MaxGroupBy = 2;

        private const string DateFormat = "yyyy-MM-dd";

        private static readonly IReadOnlySet<string> GroupParameters = new HashSet<string> { StatsParameters.GroupBy, StatsParameters.Sort, StatsParameters.Limit };

        private readonly List<StatsFilter> filters = new List<StatsFilter>();

        public StatsRequest(StatsSource source, TimeProvider timeProvider)
        {
            this.Source = source;
            this.Calendar = new StatsCalendar(timeProvider);
        }

        public StatsSource Source { get; }

        public StatsCalendar Calendar { get; }

        public IReadOnlyList<StatsAxis> GroupBy { get; private set; } = Array.Empty<StatsAxis>();

        public StatsMeasure Sort { get; private set; }

        public int? Limit { get; private set; }

        public bool? InStock { get; private set; }

        public DateOnly? From { get; private set; }

        public DateOnly? To { get; private set; }

        public StatsDirection? Direction { get; private set; }

        public IReadOnlyList<StatsFilter> Filters
        {
            get
            {
                return this.filters;
            }
        }

        public bool HasFilters
        {
            get
            {
                return this.filters.Count > 0 || this.From != null || this.To != null || this.Direction != null;
            }
        }

        public IEnumerable<StatsAxis> Axes
        {
            get
            {
                return this.GroupBy.Concat(this.filters.Select(filter => filter.Axis)).Distinct();
            }
        }

        public bool IsOverlapping
        {
            get
            {
                return this.GroupBy.Any(axis => axis.IsMultiple);
            }
        }

        public static StatsRequest Parse(StatsSource source, IQueryCollection query, TimeProvider timeProvider)
        {
            StatsRequest request = new StatsRequest(source, timeProvider);

            foreach (string name in query.Keys)
            {
                request.Read(name, query[name].Count == 1 ? query[name][0] : null);
            }

            request.Validate();

            return request;
        }

        public bool TryReadFilter(string name, string value)
        {
            if (GroupParameters.Contains(name))
            {
                return false;
            }

            this.Read(name, value);

            return true;
        }

        public void Validate()
        {
            if (this.From > this.To)
            {
                throw Invalid(StatsParameters.To);
            }

            if (this.Sort?.IsAvailable(this) == false)
            {
                throw Invalid(StatsParameters.Sort);
            }
        }

        public bool IsMatch(StatsRow row)
        {
            return this.filters.All(filter => filter.IsMatch(row));
        }

        public bool IsInPeriod(DateTime? localDate)
        {
            if (this.From == null && this.To == null)
            {
                return true;
            }

            DateOnly? day = localDate == null ? null : DateOnly.FromDateTime(localDate.Value);

            return day != null && (this.From == null || day >= this.From) && (this.To == null || day <= this.To);
        }

        private void Read(string name, string value)
        {
            if (!this.Source.Parameters.Contains(name))
            {
                this.filters.Add(StatsFilter.Read(this.Source.Axes, name, value) ?? throw new CellarRequestException(CellarErrors.UnknownParameter, name));

                return;
            }

            switch (name)
            {
                case StatsParameters.GroupBy:
                    this.GroupBy = this.ParseGroupBy(value) ?? throw Invalid(name);
                    break;
                case StatsParameters.Sort:
                    this.Sort = this.Source.Measures.FirstOrDefault(measure => measure.Name == value && measure.IsSortable) ?? throw Invalid(name);
                    break;
                case StatsParameters.Limit:
                    this.Limit = int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int limit) && limit > 0 ? limit : throw Invalid(name);
                    break;
                case StatsParameters.InStock:
                    this.InStock = value switch
                    {
                        "true" => true,
                        "false" => false,
                        _ => throw Invalid(name)
                    };
                    break;
                case StatsParameters.Direction:
                    this.Direction = value switch
                    {
                        "in" => StatsDirection.In,
                        "out" => StatsDirection.Out,
                        _ => throw Invalid(name)
                    };
                    break;
                case StatsParameters.From:
                    this.From = ParseDate(value) ?? throw Invalid(name);
                    break;
                case StatsParameters.To:
                    this.To = ParseDate(value) ?? throw Invalid(name);
                    break;
                default:
                    this.Calendar.TryRead(name, value);
                    break;
            }
        }

        private IReadOnlyList<StatsAxis> ParseGroupBy(string value)
        {
            StatsAxis[] groupBy = (value ?? string.Empty).Split(',').Select(name => this.Source.Axes.FirstOrDefault(axis => axis.Name == name)).ToArray();

            return groupBy.Length > MaxGroupBy || groupBy.Contains(null) || groupBy.Distinct().Count() != groupBy.Length || groupBy.Count(axis => axis.IsMultiple) > 1 ? null : groupBy;
        }

        private static DateOnly? ParseDate(string value)
        {
            return DateOnly.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date) ? date : null;
        }

        private static CellarRequestException Invalid(string name)
        {
            return new CellarRequestException(CellarErrors.InvalidParameter, name);
        }
    }
}
