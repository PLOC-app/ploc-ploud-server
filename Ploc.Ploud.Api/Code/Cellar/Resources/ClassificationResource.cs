using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class ClassificationResource : ListItemResource<Classification>
    {
        public override string Name => "classifications";

        public override string SingularName => "classification";
    }
}
