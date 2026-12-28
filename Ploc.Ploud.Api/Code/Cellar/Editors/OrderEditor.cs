using Ploc.Ploud.Library;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class OrderEditor : CellarEditor<Order>
    {
        private const int CurrencyLength = 3;

        private const int MaxBottles = 100000;

        private const double MaxPrice = 10000000;

        private const string WineField = "wine";

        private const string PurchasesField = "purchases";

        private const string ConsumptionsField = "consumptions";

        private const string CurrencyField = "currency";

        protected override async Task ReadAsync(CellarChanges changes, CellarFields fields, Order order, bool isNew)
        {
            string wine = await ReadReferenceAsync<Wine>(changes, fields, WineField, order.Wine);

            if (isNew ? wine == null : wine != order.Wine)
            {
                throw fields.Invalid(WineField);
            }

            if (isNew)
            {
                order.When = changes.Now;
            }

            order.Wine = wine;
            order.Vendor = await ReadReferenceAsync<Vendor>(changes, fields, "vendor", order.Vendor);
            bool hasQuantity = isNew || fields.Contains(PurchasesField) || fields.Contains(ConsumptionsField);
            fields.Date("date", value => order.When = value);
            fields.Integer(PurchasesField, 0, MaxBottles, value => order.Purchases = value);
            fields.Integer(ConsumptionsField, 0, MaxBottles, value => order.Consumptions = value);
            fields.Number("unitPrice", 0, MaxPrice, value => order.UnitPrice = (float)value);
            fields.Text(CurrencyField, CurrencyLength, value => order.Currency = value == null || CellarValues.IsCurrency(value) ? value : throw fields.Invalid(CurrencyField));
            fields.Choice<OccasionType>("occasion", CellarEnums.ParseOccasion, value => order.Occasion = value);
            fields.Text("comments", MaxTextLength, value => order.Comments = value);

            if (hasQuantity && order.Purchases <= 0 && order.Consumptions <= 0)
            {
                throw fields.Invalid(PurchasesField);
            }
        }

        protected override void OnSaved(CellarChanges changes, Order order)
        {
            changes.CountBottles(order.Wine);
        }

        protected override Task OnDeletingAsync(CellarChanges changes, Order order)
        {
            changes.CountBottles(order.Wine);

            return Task.CompletedTask;
        }
    }
}
