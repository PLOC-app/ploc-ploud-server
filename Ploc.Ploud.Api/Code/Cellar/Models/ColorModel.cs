using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class ColorModel : CellarObjectModel
    {
        public ColorModel(Color color)
            : base(color)
        {
            this.Hex = CellarValues.Color(color.Red, color.Green, color.Blue);
            this.OcValue = CellarEnums.ColorFamily(color.OcColor);
        }

        public string Hex { get; }

        public string OcValue { get; }
    }
}
