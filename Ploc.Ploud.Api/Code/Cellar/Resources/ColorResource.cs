using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class ColorResource : ListItemResource<Color>
    {
        public override string Name => "colors";

        protected override CellarObjectModel Map(Color color)
        {
            return new ColorModel(color);
        }
    }
}
