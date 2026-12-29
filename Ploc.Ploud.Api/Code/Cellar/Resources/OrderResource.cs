using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class OrderResource : CellarResource<Order>
    {
        public override string Name => "orders";

        public override string SingularName => "order";

        public override StatsSource Stats => OrderStats.Source;

        public override IReadOnlyList<string> SearchColumns { get; } = Array.Empty<string>();

        protected override IReadOnlyList<CellarOrder> Orders { get; } = new[] { new CellarOrder("date", true) };

        protected override async Task<IReadOnlySet<string>> GetMatchesAsync(ICellarReader reader, StatsRequest request)
        {
            return (await OrderStats.GetRowsAsync(reader, request)).Select(row => row.Order.Identifier).ToHashSet(StringComparer.Ordinal);
        }

        protected override async Task<IReadOnlyList<object>> MapAsync(ICellarReader reader, IReadOnlyList<Order> orders, IReadOnlySet<string> includes)
        {
            IReadOnlyDictionary<string, string> wineNames = await reader.GetNamesAsync<Wine>(orders.Select(order => order.Wine));
            IReadOnlyDictionary<string, string> vendorNames = await reader.GetNamesAsync<Vendor>(orders.Select(order => order.Vendor));

            return orders.Select(order => new OrderModel(order)
            {
                Wine = ReferenceModel.From(order.Wine, wineNames),
                Vendor = ReferenceModel.From(order.Vendor, vendorNames)
            }).ToList();
        }
    }
}
