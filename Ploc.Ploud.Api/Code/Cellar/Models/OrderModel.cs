using Ploc.Ploud.Library;
using System;

namespace Ploc.Ploud.Api
{
    public sealed class OrderModel : CellarObjectModel
    {
        public OrderModel(Order order)
            : base(order)
        {
            this.Date = CellarValues.Date(order.When);
            this.Purchases = order.Purchases;
            this.Consumptions = order.Consumptions;
            this.UnitPrice = CellarValues.Price(order.UnitPrice);
            this.Amount = CellarValues.Amount(order.UnitPrice, order.Purchases);
            this.Currency = CellarValues.Text(order.Currency);
            this.Occasion = CellarEnums.Occasion(order.Occasion);
            this.Comments = CellarValues.Text(order.Comments);
            this.ProductUrl = CellarValues.Text(order.ProductUrl);
        }

        public ReferenceModel Wine { get; init; }

        public ReferenceModel Vendor { get; init; }

        public DateTime? Date { get; }

        public int Purchases { get; }

        public int Consumptions { get; }

        public float? UnitPrice { get; }

        public double? Amount { get; }

        public string Currency { get; }

        public string Occasion { get; }

        public string Comments { get; }

        public string ProductUrl { get; }
    }
}
