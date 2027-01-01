using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class OwnerResource : ContactResource<Owner>
    {
        public override string Name => "owners";

        public override string SingularName => "owner";
    }
}
