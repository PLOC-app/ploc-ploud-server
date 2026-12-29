using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class StatsCalculator
    {
        private readonly IReadOnlyList<StatsAxis> axes;
        private readonly IReadOnlyList<StatsMeasure> measures;
        private readonly StatsMeasure mainMeasure;

        public StatsCalculator(IReadOnlyList<StatsAxis> axes, IReadOnlyList<StatsMeasure> measures, StatsMeasure mainMeasure)
        {
            this.axes = axes;
            this.measures = measures;
            this.mainMeasure = mainMeasure;
        }

        public IReadOnlyDictionary<string, object> GetTotal(IReadOnlyCollection<StatsRow> rows)
        {
            OrderedDictionary<string, object> total = new OrderedDictionary<string, object>();
            this.AddMeasures(total, rows);

            return total;
        }

        public async Task<IReadOnlyList<IReadOnlyDictionary<string, object>>> GetGroupsAsync(ICellarReader reader, IReadOnlyCollection<StatsRow> rows, StatsMeasure sort)
        {
            if (this.axes.Count == 0)
            {
                return Array.Empty<IReadOnlyDictionary<string, object>>();
            }

            List<ILookup<object, StatsValue>> values = new List<ILookup<object, StatsValue>>();

            foreach (StatsAxis axis in this.axes)
            {
                values.Add(await this.GetValuesAsync(reader, axis, rows));
            }

            IEnumerable<StatsGroup> groups = rows
                .GroupBy(row => (First: this.axes[0].GetKey(row), Last: this.axes[^1].GetKey(row)))
                .Select(group => new StatsGroup(values[0][group.Key.First].Single(), values[^1][group.Key.Last].Single(), group.ToList()));

            return Order(groups, sort).Select(this.Map).ToList();
        }

        private async Task<ILookup<object, StatsValue>> GetValuesAsync(ICellarReader reader, StatsAxis axis, IReadOnlyCollection<StatsRow> rows)
        {
            Func<object, StatsLabel> getLabel = await axis.GetLabelsAsync(reader);
            var items = rows
                .GroupBy(axis.GetKey)
                .Select(group => (group.Key, Label: group.Key == null ? null : getLabel(group.Key), Quantity: this.mainMeasure.Compute(group.ToList())))
                .OrderBy(item => item.Key == null);
            var orderedItems = axis.IsOrdered
                ? items.ThenBy(item => item.Key)
                : items
                    .ThenByDescending(item => item.Quantity)
                    .ThenBy(item => item.Label?.Text == null)
                    .ThenBy(item => item.Label?.Text, CellarSearch.Comparer)
                    .ThenBy(item => item.Key?.ToString(), StringComparer.Ordinal);

            return orderedItems.Select((item, position) => (item.Key, Value: new StatsValue(item.Label, position))).ToLookup(item => item.Key, item => item.Value);
        }

        private static IEnumerable<StatsGroup> Order(IEnumerable<StatsGroup> groups, StatsMeasure sort)
        {
            IOrderedEnumerable<StatsGroup> orderedGroups = sort == null
                ? groups.OrderBy(group => group.First.Position)
                : groups
                    .OrderBy(group => group.First.Label == null || group.Last.Label == null)
                    .ThenByDescending(group => sort.Compute(group.Rows))
                    .ThenBy(group => group.First.Position);

            return orderedGroups.ThenBy(group => group.Last.Position);
        }

        private IReadOnlyDictionary<string, object> Map(StatsGroup group)
        {
            OrderedDictionary<string, object> values = new OrderedDictionary<string, object>
            {
                [this.axes[0].Name] = group.First.Label?.Value,
                [this.axes[^1].Name] = group.Last.Label?.Value
            };
            this.AddMeasures(values, group.Rows);

            return values;
        }

        private void AddMeasures(OrderedDictionary<string, object> values, IReadOnlyCollection<StatsRow> rows)
        {
            foreach (StatsMeasure measure in this.measures)
            {
                values.Add(measure.Name, measure.Compute(rows));
            }
        }

        private sealed record StatsValue(StatsLabel Label, int Position);

        private sealed record StatsGroup(StatsValue First, StatsValue Last, IReadOnlyCollection<StatsRow> Rows);
    }
}
