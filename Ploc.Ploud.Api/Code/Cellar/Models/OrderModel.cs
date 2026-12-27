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
            this.Purchased = order.Purchases;
            this.Consumed = order.Consumptions;
            this.UnitPrice = CellarValues.Number(order.UnitPrice);
            this.Currency = CellarValues.Text(order.Currency);
            this.Occasion = CellarEnums.Occasion(order.Occasion);
            this.Comments = CellarValues.Text(order.Comments);
            this.ProductUrl = CellarValues.Text(order.ProductUrl);
        }

        public ReferenceModel Wine { get; init; }

        public ReferenceModel Vendor { get; init; }

        public DateTime? Date { get; }

        public int Purchased { get; }

        public int Consumed { get; }

        public float? UnitPrice { get; }

        public string Currency { get; }

        public string Occasion { get; }

        public string Comments { get; }

        public string ProductUrl { get; }
    }
}
