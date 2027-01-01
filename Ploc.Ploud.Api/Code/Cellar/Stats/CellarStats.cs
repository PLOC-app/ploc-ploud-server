using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class CellarStats
    {
        private readonly StatsRequest wines;
        private readonly StatsRequest racks;
        private readonly StatsRequest orders;
        private readonly StatsRequest tastingNotes;

        private CellarStats(IQueryCollection query, TimeProvider timeProvider)
        {
            this.wines = CreateRequest(WineStats.Source, query, timeProvider, (StatsParameters.GroupBy, "phase"), (StatsParameters.InStock, "true"));
            this.racks = CreateRequest(RackStats.Source, query, timeProvider);
            this.orders = CreateRequest(OrderStats.Source, query, timeProvider);
            this.tastingNotes = CreateRequest(TastingNotesStats.Source, query, timeProvider);
        }

        public static CellarStats Parse(IQueryCollection query, TimeProvider timeProvider)
        {
            string unknownParameter = query.Keys.FirstOrDefault(name => name != StatsParameters.TimeZone);

            return unknownParameter == null ? new CellarStats(query, timeProvider) : throw new CellarRequestException(CellarErrors.UnknownParameter, unknownParameter);
        }

        public async Task<CellarStatsModel> GetAsync(ICellarReader reader)
        {
            DateOnly today = this.wines.Calendar.Today;
            IReadOnlyList<StatsRow> orders = await OrderStats.GetRowsAsync(reader, this.orders);

            return new CellarStatsModel(
                this.wines.Calendar.TimeZone.Id,
                MapWines(await WineStats.GetRowsAsync(reader, this.wines)),
                MapRacks(await RackStats.GetRowsAsync(reader, this.racks)),
                MapPeriods(orders.Where(row => row.Purchases > 0).ToList(), today, MapPurchases),
                MapPeriods(orders.Where(row => row.Consumptions > 0).ToList(), today, MapConsumptions),
                MapPeriods(await TastingNotesStats.GetRowsAsync(reader, this.tastingNotes), today, MapTastingNotes));
        }

        private static StatsRequest CreateRequest(StatsSource source, IQueryCollection query, TimeProvider timeProvider, params (string Name, string Value)[] parameters)
        {
            Dictionary<string, StringValues> values = query.ToDictionary(parameter => parameter.Key, parameter => parameter.Value);

            foreach ((string name, string value) in parameters)
            {
                values.Add(name, value);
            }

            return StatsRequest.Parse(source, new QueryCollection(values), timeProvider);
        }

        private static CellarWineStatsModel MapWines(IReadOnlyList<StatsRow> rows)
        {
            ILookup<WinePhase?, StatsRow> phases = rows.ToLookup(row => WinePhases.Get(row.Wine, row.Year.Value));

            return new CellarWineStatsModel(
                rows.Count,
                WineStats.Source.Compute("bottles", rows),
                WineStats.Source.Compute("unracked", rows),
                WineStats.Source.Compute("estimateValue", rows),
                WineStats.Source.Compute("estimatedBottles", rows),
                new CellarPhasesModel(
                    GetBottles(WinePhase.TooYoung),
                    GetBottles(WinePhase.Ready),
                    GetBottles(WinePhase.Apogee),
                    GetBottles(WinePhase.Past),
                    GetBottles(null)));

            double? GetBottles(WinePhase? phase)
            {
                return WineStats.Source.Compute("bottles", phases[phase].ToList());
            }
        }

        private static CellarRackStatsModel MapRacks(IReadOnlyList<StatsRow> rows)
        {
            return new CellarRackStatsModel(
                RackStats.Source.Compute("occupied", rows),
                RackStats.Source.Compute("capacity", rows),
                RackStats.Source.Compute("free", rows));
        }

        private static CellarPeriodsModel<T> MapPeriods<T>(IReadOnlyList<StatsRow> rows, DateOnly today, Func<DateOnly, DateOnly, IReadOnlyList<StatsRow>, T> map)
        {
            DateOnly month = new DateOnly(today.Year, today.Month, 1);

            return new CellarPeriodsModel<T>(
                Map(month, today),
                Map(month.AddMonths(-1), month.AddDays(-1)),
                Map(new DateOnly(today.Year, 1, 1), today),
                Map(today.AddYears(-1).AddDays(1), today));

            T Map(DateOnly from, DateOnly to)
            {
                return map(from, to, rows.Where(row => IsBetween(row.LocalDate, from, to)).ToList());
            }
        }

        private static bool IsBetween(DateTime? localDate, DateOnly from, DateOnly to)
        {
            return localDate != null && DateOnly.FromDateTime(localDate.Value) >= from && DateOnly.FromDateTime(localDate.Value) <= to;
        }

        private static CellarPurchasesModel MapPurchases(DateOnly from, DateOnly to, IReadOnlyList<StatsRow> rows)
        {
            return new CellarPurchasesModel(from, to, rows.Count, OrderStats.Source.Compute("purchases", rows), OrderStats.GetSpent(rows));
        }

        private static CellarConsumptionsModel MapConsumptions(DateOnly from, DateOnly to, IReadOnlyList<StatsRow> rows)
        {
            return new CellarConsumptionsModel(from, to, rows.Count, OrderStats.Source.Compute("consumptions", rows), OrderStats.GetOccasions(rows));
        }

        private static CellarTastingNotesModel MapTastingNotes(DateOnly from, DateOnly to, IReadOnlyList<StatsRow> rows)
        {
            return new CellarTastingNotesModel(from, to, rows.Count, TastingNotesStats.Source.Compute("rated", rows), TastingNotesStats.Source.Compute("averageNote", rows));
        }
    }
}
