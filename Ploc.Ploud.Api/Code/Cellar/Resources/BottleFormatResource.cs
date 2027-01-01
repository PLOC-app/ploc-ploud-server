using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class BottleFormatResource : ListItemResource<BottleFormat>
    {
        public override string Name => "bottle-formats";

        public override string SingularName => "bottleFormat";

        protected override CellarObjectModel Map(BottleFormat bottleFormat)
        {
            return new BottleFormatModel(bottleFormat);
        }
    }
}
