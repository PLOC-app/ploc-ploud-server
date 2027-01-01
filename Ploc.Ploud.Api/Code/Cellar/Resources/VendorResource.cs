using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class VendorResource : ContactResource<Vendor>
    {
        public override string Name => "vendors";

        public override string SingularName => "vendor";
    }
}
