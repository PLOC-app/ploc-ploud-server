using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class OwnerEditor : ContactEditor<Owner, Wine>
    {
        protected override string LinkedColumn => "owner";

        protected override void Unlink(Wine wine)
        {
            wine.Owner = null;
        }
    }
}
