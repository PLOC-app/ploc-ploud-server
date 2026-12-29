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

        private const string GroupByParameter = "groupBy";

        private const string SortParameter = "sort";

        private const string LimitParameter = "limit";

        private const string InStockParameter = "inStock";

        private readonly List<StatsFilter> filters = new List<StatsFilter>();

        private StatsRequest(TimeProvider timeProvider)
        {
            this.Calendar = new StatsCalendar(timeProvider);
        }

        public StatsCalendar Calendar { get; }

        public IReadOnlyList<StatsAxis> GroupBy { get; private set; } = Array.Empty<StatsAxis>();

        public StatsMeasure Sort { get; private set; }

        public int? Limit { get; private set; }

        public bool? InStock { get; private set; }

        public IReadOnlyList<StatsFilter> Filters
        {
            get
            {
                return this.filters;
            }
        }

        public static StatsRequest Parse(IReadOnlyList<StatsAxis> axes, IReadOnlyList<StatsMeasure> measures, IQueryCollection query, TimeProvider timeProvider)
        {
            StatsRequest request = new StatsRequest(timeProvider);

            foreach (string name in query.Keys)
            {
                request.Read(axes, measures, name, query[name].Count == 1 ? query[name][0] : null);
            }

            return request;
        }

        private void Read(IReadOnlyList<StatsAxis> axes, IReadOnlyList<StatsMeasure> measures, string name, string value)
        {
            switch (name)
            {
                case GroupByParameter:
                    this.GroupBy = ParseGroupBy(axes, value) ?? throw Invalid(name);
                    break;
                case SortParameter:
                    this.Sort = measures.FirstOrDefault(measure => measure.Name == value) ?? throw Invalid(name);
                    break;
                case LimitParameter:
                    this.Limit = int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int limit) && limit > 0 ? limit : throw Invalid(name);
                    break;
                case InStockParameter:
                    this.InStock = value switch
                    {
                        "true" => true,
                        "false" => false,
                        _ => throw Invalid(name)
                    };
                    break;
                default:
                    if (!this.Calendar.TryRead(name, value))
                    {
                        this.filters.Add(StatsFilter.Read(axes, name, value) ?? throw new CellarRequestException(CellarErrors.UnknownParameter, name));
                    }

                    break;
            }
        }

        private static IReadOnlyList<StatsAxis> ParseGroupBy(IReadOnlyList<StatsAxis> axes, string value)
        {
            StatsAxis[] groupBy = (value ?? string.Empty).Split(',').Select(name => axes.FirstOrDefault(axis => axis.Name == name)).ToArray();

            return groupBy.Length > MaxGroupBy || groupBy.Contains(null) || groupBy.Distinct().Count() != groupBy.Length || groupBy.Count(axis => axis.IsMultiple) > 1 ? null : groupBy;
        }

        private static CellarRequestException Invalid(string name)
        {
            return new CellarRequestException(CellarErrors.InvalidParameter, name);
        }
    }
}
