using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class RackItemResource : CellarResource<RackItem>
    {
        public override string Name => "rack-items";

        public override string SingularName => "rackItem";

        public override StatsSource Stats => RackStats.Source;

        public override IReadOnlyList<string> SearchColumns { get; } = Array.Empty<string>();

        protected override IReadOnlyList<CellarOrder> Orders { get; } = new[] { new CellarOrder("rack"), new CellarOrder("row"), new CellarOrder("column") };

        protected override async Task<IReadOnlySet<string>> GetMatchesAsync(ICellarReader reader, StatsRequest request)
        {
            return (await RackStats.GetRowsAsync(reader, request)).Select(row => row.Slot.RackItem).Where(identifier => identifier != null).ToHashSet(StringComparer.Ordinal);
        }

        protected override async Task<IReadOnlyList<object>> MapAsync(ICellarReader reader, IReadOnlyList<RackItem> rackItems, IReadOnlySet<string> includes)
        {
            IReadOnlyDictionary<string, Rack> racks = (await reader.GetAllAsync<Rack>(rackItems.Select(rackItem => rackItem.Rack))).ToDictionary(rack => rack.Identifier, StringComparer.Ordinal);
            IReadOnlyDictionary<string, string> wineNames = await reader.GetNamesAsync<Wine>(rackItems.Select(rackItem => rackItem.Wine));

            return rackItems.Select(rackItem => new RackItemModel(rackItem)
            {
                Rack = ReferenceModel.From(rackItem.Rack, racks),
                Caption = RackCaptionModel.From(racks.GetValueOrDefault(rackItem.Rack ?? string.Empty), rackItem.Row, rackItem.Column),
                Wine = ReferenceModel.From(rackItem.Wine, wineNames)
            }).ToList();
        }
    }
}
