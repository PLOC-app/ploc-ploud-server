using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class GrapesResource : ListItemResource<Grapes>
    {
        public override string Name => "grapes";

        public override string SingularName => "grape";
    }
}
