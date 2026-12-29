using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public static class RackStats
    {
        private static readonly IReadOnlyList<string> RackColumns = new[] { "rows", "columns" };

        private static readonly IReadOnlyList<string> RackItemColumns = new[] { "rack", "wine", "row", "column", "tags" };

        private static readonly StatsMeasure Occupied = new StatsMeasure("occupied", rows => rows.Count(row => row.Slot.IsOccupied));

        public static StatsSource Source { get; } = new StatsSource(
            RackAxes.All,
            new[]
            {
                new StatsMeasure("wines", rows => rows.Where(row => row.Slot.IsOccupied).Select(row => row.Wine.Identifier).Distinct(StringComparer.Ordinal).Count()),
                Occupied,
                new StatsMeasure("capacity", rows => rows.Sum(row => (double)row.Slot.Capacity)) { IsAvailable = HasEmptySlots },
                new StatsMeasure("free", rows => rows.Sum(row => (double)row.Slot.Free)) { IsAvailable = HasEmptySlots }
            },
            Occupied,
            new HashSet<string>
            {
                StatsParameters.GroupBy,
                StatsParameters.Sort,
                StatsParameters.Limit,
                StatsParameters.TimeZone,
                StatsParameters.PhaseYear
            });

        public static async Task<RackStatsModel> GetAsync(ICellarReader reader, StatsRequest request)
        {
            IReadOnlyList<StatsRow> rows = await GetRowsAsync(reader, request);
            StatsResult result = await new StatsCalculator(request).GetResultAsync(reader, rows);

            return new RackStatsModel(
                request.GroupBy.Select(axis => axis.Name).ToList(),
                request.IsOverlapping,
                request.Calendar.TimeZone.Id,
                request.Calendar.PhaseYear,
                result.Total,
                result.GroupCount,
                result.Groups);
        }

        public static async Task<IReadOnlyList<StatsRow>> GetRowsAsync(ICellarReader reader, StatsRequest request)
        {
            IReadOnlyList<Rack> racks = await reader.GetPartialAsync<Rack>(RackColumns);
            ILookup<string, RackItem> rackItems = (await reader.GetPartialAsync<RackItem>(RackItemColumns)).ToLookup(rackItem => rackItem.Rack ?? string.Empty, StringComparer.Ordinal);
            IReadOnlyDictionary<string, Wine> wines = await WineStats.GetWinesAsync(reader, request);
            HashSet<string> identifiers = racks.Select(rack => rack.Identifier).ToHashSet(StringComparer.Ordinal);
            int phaseYear = request.Calendar.PhaseYear;
            bool hasEmptySlots = HasEmptySlots(request);

            return racks
                .SelectMany(rack => GetSlots(rack, rackItems[rack.Identifier]))
                .Concat(rackItems.Where(group => !identifiers.Contains(group.Key)).SelectMany(group => group).Select(rackItem => CreateSlot(rackItem, false)))
                .Where(slot => hasEmptySlots || slot.Slot.IsOccupied)
                .Select(slot => CreateRow(slot.Wine, slot.Slot, wines, phaseYear))
                .Where(request.IsMatch)
                .ToList();
        }

        private static bool HasEmptySlots(StatsRequest request)
        {
            return !request.Axes.Any(WineAxes.All.Contains);
        }

        private static IEnumerable<(string Wine, StatsSlot Slot)> GetSlots(Rack rack, IEnumerable<RackItem> rackItems)
        {
            HashSet<(int Row, int Column)> positions = new HashSet<(int Row, int Column)>();
            List<(string Wine, StatsSlot Slot)> slots = rackItems
                .OrderByDescending(IsOccupied)
                .Select(rackItem => CreateSlot(rackItem, IsInside(rack, rackItem) && positions.Add((rackItem.Row, rackItem.Column))))
                .ToList();
            long others = (long)Math.Max(rack.Rows, 0) * Math.Max(rack.Columns, 0) - positions.Count;

            if (others > 0 || slots.Count == 0)
            {
                slots.Add((null, new StatsSlot(null, rack.Identifier, null, false, others, others)));
            }

            return slots;
        }

        private static (string Wine, StatsSlot Slot) CreateSlot(RackItem rackItem, bool isCounted)
        {
            bool isOccupied = IsOccupied(rackItem);

            return (rackItem.Wine, new StatsSlot(rackItem.Identifier, rackItem.Rack, rackItem.Tags, isOccupied, isCounted ? 1 : 0, isCounted && !isOccupied ? 1 : 0));
        }

        private static StatsRow CreateRow(string identifier, StatsSlot slot, IReadOnlyDictionary<string, Wine> wines, int phaseYear)
        {
            Wine wine = wines.GetValueOrDefault(identifier ?? string.Empty);

            return new StatsRow(wine ?? new Wine { Identifier = identifier }, phaseYear)
            {
                IsWineMissing = wine == null,
                Slot = slot
            };
        }

        private static bool IsOccupied(RackItem rackItem)
        {
            return !string.IsNullOrEmpty(rackItem.Wine);
        }

        private static bool IsInside(Rack rack, RackItem rackItem)
        {
            return rackItem.Row >= 0 && rackItem.Row < rack.Rows && rackItem.Column >= 0 && rackItem.Column < rack.Columns;
        }
    }
}
