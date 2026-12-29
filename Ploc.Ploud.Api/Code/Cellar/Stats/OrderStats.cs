using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public static class OrderStats
    {
        private static readonly IReadOnlyList<string> Columns = new[] { "wine", "vendor", "in", "out", "unitprice", "currency", "date", "occasion" };

        public static StatsSource Source { get; } = new StatsSource(
            OrderAxes.All,
            new[]
            {
                new StatsMeasure("orders", rows => rows.Count),
                new StatsMeasure("purchases", rows => rows.Sum(row => (double)row.Purchases)),
                new StatsMeasure("consumptions", rows => rows.Sum(row => (double)row.Consumptions)),
                new StatsMeasure("spent", null, GetSpent),
                StatsMeasure.LastDate
            },
            new StatsMeasure("movements", rows => rows.Sum(row => (double)row.Purchases + row.Consumptions)),
            new HashSet<string>
            {
                StatsParameters.GroupBy,
                StatsParameters.Sort,
                StatsParameters.Limit,
                StatsParameters.From,
                StatsParameters.To,
                StatsParameters.Direction,
                StatsParameters.TimeZone
            });

        public static async Task<OrderStatsModel> GetAsync(ICellarReader reader, StatsRequest request)
        {
            IReadOnlyList<StatsRow> rows = await GetRowsAsync(reader, request);
            StatsResult result = await new StatsCalculator(request).GetResultAsync(reader, rows);

            return new OrderStatsModel(
                request.GroupBy.Select(axis => axis.Name).ToList(),
                request.IsOverlapping,
                request.Calendar.TimeZone.Id,
                result.Total,
                result.GroupCount,
                result.Groups);
        }

        public static async Task<IReadOnlyList<StatsRow>> GetRowsAsync(ICellarReader reader, StatsRequest request)
        {
            IReadOnlyList<Order> orders = await reader.GetPartialAsync<Order>(Columns);
            IReadOnlyDictionary<string, Wine> wines = await WineStats.GetWinesAsync(reader, request);

            return orders
                .Select(order => CreateRow(order, wines, request))
                .Where(row => IsInDirection(row, request.Direction) && request.IsInPeriod(row.LocalDate) && request.IsMatch(row))
                .ToList();
        }

        private static StatsRow CreateRow(Order order, IReadOnlyDictionary<string, Wine> wines, StatsRequest request)
        {
            Wine wine = wines.GetValueOrDefault(order.Wine ?? string.Empty);
            DateTime? localDate = request.Calendar.GetLocalDate(order.When);

            return new StatsRow(wine ?? new Wine { Identifier = order.Wine }, localDate?.Year)
            {
                IsWineMissing = wine == null,
                Order = order,
                Date = CellarValues.Date(order.When),
                LocalDate = localDate,
                Purchases = request.Direction == StatsDirection.Out ? 0 : Math.Max(order.Purchases, 0),
                Consumptions = request.Direction == StatsDirection.In ? 0 : Math.Max(order.Consumptions, 0)
            };
        }

        private static bool IsInDirection(StatsRow row, StatsDirection? direction)
        {
            return direction == null || row.Purchases > 0 || row.Consumptions > 0;
        }

        public static IReadOnlyList<SpentModel> GetSpent(IReadOnlyCollection<StatsRow> rows)
        {
            return rows
                .Select(row => (row.Purchases, Currency: CellarValues.Text(row.Order.Currency)?.Trim().ToUpperInvariant(), Amount: CellarValues.Amount(row.Order.UnitPrice, row.Purchases)))
                .Where(purchase => purchase.Amount != null)
                .GroupBy(purchase => purchase.Currency)
                .Select(group => CreateSpent(group.Key, group.Sum(purchase => purchase.Amount.Value), group.Sum(purchase => (long)purchase.Purchases)))
                .OrderBy(spent => spent.Currency == null)
                .ThenByDescending(spent => spent.Bottles)
                .ThenBy(spent => spent.Currency, StringComparer.Ordinal)
                .ToList();
        }

        public static IReadOnlyList<OccasionBottlesModel> GetOccasions(IReadOnlyCollection<StatsRow> rows)
        {
            return rows
                .GroupBy(row => CellarEnums.Occasion(row.Order.Occasion))
                .Select(group => new OccasionBottlesModel(group.Key, group.Sum(row => (double)row.Consumptions)))
                .OrderBy(occasion => occasion.Occasion == null)
                .ThenByDescending(occasion => occasion.Bottles)
                .ThenBy(occasion => occasion.Occasion, StringComparer.Ordinal)
                .ToList();
        }

        private static SpentModel CreateSpent(string currency, double amount, long bottles)
        {
            return new SpentModel(currency, Math.Round(amount, 2), bottles, Math.Round(amount / bottles, 2));
        }
    }
}
