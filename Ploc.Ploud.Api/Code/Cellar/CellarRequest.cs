using Microsoft.AspNetCore.Http;
using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public sealed class CellarRequest
    {
        public const int DefaultPageSize = 50;

        public const int MaxPageSize = 200;

        private const string PageParameter = "page";

        private const string PageSizeParameter = "pageSize";

        private const string SearchParameter = "q";

        private const string IncludeParameter = "include";

        private readonly List<CellarCondition> conditions = new List<CellarCondition>();
        private readonly List<StatsFilter> axisFilters = new List<StatsFilter>();

        private CellarRequest(TimeProvider timeProvider)
        {
            this.Calendar = new StatsCalendar(timeProvider);
        }

        public StatsCalendar Calendar { get; }

        public int Page { get; private set; } = 1;

        public int PageSize { get; private set; } = DefaultPageSize;

        public CellarSearch Search { get; private set; }

        public IReadOnlySet<string> Includes { get; private set; } = new HashSet<string>();

        public IReadOnlyList<CellarCondition> Conditions
        {
            get
            {
                return this.conditions;
            }
        }

        public IReadOnlyList<StatsFilter> AxisFilters
        {
            get
            {
                return this.axisFilters;
            }
        }

        public static CellarRequest Parse(ICellarResource resource, IQueryCollection query, TimeProvider timeProvider)
        {
            CellarRequest request = new CellarRequest(timeProvider);

            foreach (string name in query.Keys)
            {
                request.Read(resource, name, query[name].Count == 1 ? query[name][0] : null);
            }

            return request;
        }

        public static void RejectParameters(IQueryCollection query)
        {
            if (query.Count > 0)
            {
                throw new CellarRequestException(CellarErrors.UnknownParameter, query.Keys.First());
            }
        }

        private void Read(ICellarResource resource, string name, string value)
        {
            if (name == PageParameter)
            {
                this.Page = ParseNumber(name, value, int.MaxValue);
            }
            else if (name == PageSizeParameter)
            {
                this.PageSize = ParseNumber(name, value, MaxPageSize);
            }
            else if (name == SearchParameter && resource.SearchColumns.Count > 0)
            {
                this.Search = CellarSearch.Parse(value ?? string.Empty) ?? throw Invalid(name);
            }
            else if (name == IncludeParameter && resource.Includes.Count > 0)
            {
                this.Includes = ParseIncludes(resource, name, value);
            }
            else if (resource.Filters.TryGetValue(name, out Func<string, CellarCondition> filter))
            {
                this.conditions.Add((string.IsNullOrWhiteSpace(value) ? null : filter(value)) ?? throw Invalid(name));
            }
            else if (resource.Axes.Count == 0 || !this.Calendar.TryRead(name, value))
            {
                this.axisFilters.Add(StatsFilter.Read(resource.Axes, name, value) ?? throw new CellarRequestException(CellarErrors.UnknownParameter, name));
            }
        }

        private static int ParseNumber(string name, string value, int maxValue)
        {
            return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number > 0 && number <= maxValue
                ? number
                : throw Invalid(name);
        }

        private static IReadOnlySet<string> ParseIncludes(ICellarResource resource, string name, string value)
        {
            string[] includes = (value ?? string.Empty).Split(',');

            return includes.All(resource.Includes.Contains) ? includes.ToHashSet(StringComparer.Ordinal) : throw Invalid(name);
        }

        private static CellarRequestException Invalid(string name)
        {
            return new CellarRequestException(CellarErrors.InvalidParameter, name);
        }
    }
}
