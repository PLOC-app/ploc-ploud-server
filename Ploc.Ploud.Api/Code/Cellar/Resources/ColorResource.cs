using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class ColorResource : ListItemResource<Color>
    {
        public override string Name => "colors";

        public override string SingularName => "color";

        protected override CellarObjectModel Map(Color color)
        {
            return new ColorModel(color);
        }
    }
}
