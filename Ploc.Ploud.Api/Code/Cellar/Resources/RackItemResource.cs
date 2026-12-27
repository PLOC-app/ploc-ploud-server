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

        public override IReadOnlyDictionary<string, Func<string, CellarCondition>> Filters { get; } = new Dictionary<string, Func<string, CellarCondition>>
        {
            ["rack"] = CellarFilters.Identifier("rack"),
            ["wine"] = CellarFilters.Identifier("wine")
        };

        public override IReadOnlyList<string> SearchColumns { get; } = Array.Empty<string>();

        protected override IReadOnlyList<CellarOrder> Orders { get; } = new[] { new CellarOrder("rack"), new CellarOrder("row"), new CellarOrder("column") };

        protected override async Task<IReadOnlyList<object>> MapAsync(ICellarReader reader, IReadOnlyList<RackItem> rackItems, IReadOnlySet<string> includes)
        {
            IReadOnlyDictionary<string, string> rackNames = await reader.GetNamesAsync<Rack>(rackItems.Select(rackItem => rackItem.Rack));
            IReadOnlyDictionary<string, string> wineNames = await reader.GetNamesAsync<Wine>(rackItems.Select(rackItem => rackItem.Wine));

            return rackItems.Select(rackItem => new RackItemModel(rackItem)
            {
                Rack = ReferenceModel.From(rackItem.Rack, rackNames),
                Wine = ReferenceModel.From(rackItem.Wine, wineNames)
            }).ToList();
        }
    }
}
