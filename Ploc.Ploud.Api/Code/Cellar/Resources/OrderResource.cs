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

        public override IReadOnlyDictionary<string, Func<string, CellarCondition>> Filters { get; } = new Dictionary<string, Func<string, CellarCondition>>
        {
            ["wine"] = CellarFilters.Identifier("wine")
        };

        public override IReadOnlyList<string> SearchColumns { get; } = Array.Empty<string>();

        protected override IReadOnlyList<CellarOrder> Orders { get; } = new[] { new CellarOrder("date", true) };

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
