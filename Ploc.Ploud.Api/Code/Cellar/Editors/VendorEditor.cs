using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class VendorEditor : ContactEditor<Vendor, Order>
    {
        protected override string LinkedColumn => "vendor";

        protected override void Unlink(Order order)
        {
            order.Vendor = null;
        }
    }
}
