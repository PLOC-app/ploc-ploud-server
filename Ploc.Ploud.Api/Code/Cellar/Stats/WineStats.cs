using Microsoft.AspNetCore.Http;
using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public static class WineStats
    {
        private const string BottlesColumn = "bottles";

        private static readonly StatsMeasure Bottles = new StatsMeasure("bottles", rows => rows.Sum(GetBottles));

        private static readonly IReadOnlyList<StatsMeasure> Measures = new[]
        {
            new StatsMeasure("wines", rows => rows.Count),
            Bottles,
            new StatsMeasure("unracked", rows => rows.Sum(row => Math.Max(GetBottles(row) - row.RackedBottles, 0))),
            new StatsMeasure("value", GetValue),
            new StatsMeasure("pricedBottles", rows => rows.Where(IsPriced).Sum(GetBottles))
        };

        public static StatsRequest Parse(IQueryCollection query, TimeProvider timeProvider)
        {
            return StatsRequest.Parse(WineAxes.All, Measures, query, timeProvider);
        }

        public static async Task<WineStatsModel> GetAsync(ICellarReader reader, StatsRequest request, string currency)
        {
            IEnumerable<string> columns = request.GroupBy.Concat(request.Filters.Select(filter => filter.Axis)).SelectMany(axis => axis.Columns).Append(BottlesColumn).Append("estimateprice");
            IReadOnlyList<Wine> wines = await reader.GetPartialAsync<Wine>(columns.Distinct().ToList());
            ILookup<string, RackItem> rackItems = (await reader.GetPartialAsync<RackItem>(new[] { "wine" })).ToLookup(rackItem => rackItem.Wine);
            int phaseYear = request.Calendar.PhaseYear;
            List<StatsRow> rows = wines
                .Select(wine => new StatsRow(wine, phaseYear, rackItems[wine.Identifier].Count()))
                .Where(row => (request.InStock == null || request.InStock == row.Wine.Bottles > 0) && request.Filters.All(filter => filter.IsMatch(row)))
                .ToList();
            StatsCalculator calculator = new StatsCalculator(request.GroupBy, request.Filters, Measures, Bottles);
            IReadOnlyList<IReadOnlyDictionary<string, object>> groups = await calculator.GetGroupsAsync(reader, rows, request.Sort);

            return new WineStatsModel(
                request.GroupBy.Select(axis => axis.Name).ToList(),
                request.GroupBy.Any(axis => axis.IsMultiple),
                request.Calendar.TimeZone.Id,
                phaseYear,
                currency,
                calculator.GetTotal(rows),
                groups.Count,
                groups.Take(request.Limit ?? int.MaxValue).ToList());
        }

        public static async Task<IReadOnlySet<string>> GetIdentifiersAsync(ICellarReader reader, IReadOnlyList<StatsFilter> filters, int phaseYear)
        {
            IReadOnlyList<Wine> wines = await reader.GetPartialAsync<Wine>(filters.SelectMany(filter => filter.Axis.Columns).Distinct().ToList());

            return wines
                .Where(wine => filters.All(filter => filter.IsMatch(new StatsRow(wine, phaseYear))))
                .Select(wine => wine.Identifier)
                .ToHashSet(StringComparer.Ordinal);
        }

        private static double GetBottles(StatsRow row)
        {
            return Math.Max(row.Wine.Bottles, 0);
        }

        private static bool IsPriced(StatsRow row)
        {
            return CellarValues.Amount(row.Wine.EstimatePrice, row.Wine.Bottles) != null;
        }

        private static double? GetValue(IReadOnlyCollection<StatsRow> rows)
        {
            double[] amounts = rows.Select(row => CellarValues.Amount(row.Wine.EstimatePrice, row.Wine.Bottles)).OfType<double>().ToArray();

            return amounts.Length == 0 ? null : Math.Round(amounts.Sum(), 2);
        }
    }
}
