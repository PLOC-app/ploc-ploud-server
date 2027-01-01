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

        private const string EstimatePriceColumn = "estimateprice";

        private static readonly StatsMeasure Bottles = new StatsMeasure("bottles", rows => rows.Sum(GetBottles));

        public static StatsSource Source { get; } = new StatsSource(
            WineAxes.All,
            new[]
            {
                new StatsMeasure("wines", rows => rows.Count),
                Bottles,
                new StatsMeasure("unracked", rows => rows.Sum(row => Math.Max(GetBottles(row) - row.RackedBottles, 0))),
                new StatsMeasure("estimateValue", GetEstimateValue),
                new StatsMeasure("estimatedBottles", rows => rows.Where(IsEstimated).Sum(GetBottles))
            },
            Bottles,
            new HashSet<string>
            {
                StatsParameters.GroupBy,
                StatsParameters.Sort,
                StatsParameters.Limit,
                StatsParameters.InStock,
                StatsParameters.TimeZone,
                StatsParameters.PhaseYear
            });

        public static async Task<WineStatsModel> GetAsync(ICellarReader reader, StatsRequest request, string currency)
        {
            IReadOnlyList<StatsRow> rows = await GetRowsAsync(reader, request);
            StatsResult result = await new StatsCalculator(request).GetResultAsync(reader, rows);

            return new WineStatsModel(
                request.GroupBy.Select(axis => axis.Name).ToList(),
                request.IsOverlapping,
                request.Calendar.TimeZone.Id,
                request.Calendar.PhaseYear,
                currency,
                result.Total,
                result.GroupCount,
                result.Groups);
        }

        public static async Task<IReadOnlyList<StatsRow>> GetRowsAsync(ICellarReader reader, StatsRequest request)
        {
            IEnumerable<string> columns = request.Axes.SelectMany(axis => axis.Columns).Append(BottlesColumn).Append(EstimatePriceColumn);
            IReadOnlyList<Wine> wines = await reader.GetPartialAsync<Wine>(columns.ToList());
            ILookup<string, RackItem> rackItems = (await reader.GetPartialAsync<RackItem>(new[] { "wine" })).ToLookup(rackItem => rackItem.Wine);
            int phaseYear = request.Calendar.PhaseYear;

            return wines
                .Select(wine => new StatsRow(wine, phaseYear) { RackedBottles = rackItems[wine.Identifier].Count() })
                .Where(row => (request.InStock == null || request.InStock == row.Wine.Bottles > 0) && request.IsMatch(row))
                .ToList();
        }

        public static async Task<IReadOnlyDictionary<string, Wine>> GetWinesAsync(ICellarReader reader, StatsRequest request)
        {
            List<StatsAxis> axes = request.Axes.Where(WineAxes.All.Contains).ToList();
            IReadOnlyList<Wine> wines = axes.Count == 0 ? Array.Empty<Wine>() : await reader.GetPartialAsync<Wine>(axes.SelectMany(axis => axis.Columns).ToList());

            return wines.ToDictionary(wine => wine.Identifier, StringComparer.Ordinal);
        }

        public static async Task<IReadOnlySet<string>> GetIdentifiersAsync(ICellarReader reader, IReadOnlyList<StatsFilter> filters, int phaseYear)
        {
            IReadOnlyList<Wine> wines = await reader.GetPartialAsync<Wine>(filters.SelectMany(filter => filter.Axis.Columns).ToList());

            return wines
                .Where(wine => filters.All(filter => filter.IsMatch(new StatsRow(wine, phaseYear))))
                .Select(wine => wine.Identifier)
                .ToHashSet(StringComparer.Ordinal);
        }

        private static double GetBottles(StatsRow row)
        {
            return Math.Max(row.Wine.Bottles, 0);
        }

        private static bool IsEstimated(StatsRow row)
        {
            return CellarValues.Amount(row.Wine.EstimatePrice, row.Wine.Bottles) != null;
        }

        private static double? GetEstimateValue(IReadOnlyCollection<StatsRow> rows)
        {
            double[] amounts = rows.Select(row => CellarValues.Amount(row.Wine.EstimatePrice, row.Wine.Bottles)).OfType<double>().ToArray();

            return amounts.Length == 0 ? null : Math.Round(amounts.Sum(), 2);
        }
    }
}
