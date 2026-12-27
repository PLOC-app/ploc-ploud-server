using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class BottleFormatModel : CellarObjectModel
    {
        public BottleFormatModel(BottleFormat bottleFormat)
            : base(bottleFormat)
        {
            this.Volume = CellarValues.Number(bottleFormat.Volume);
        }

        public double? Volume { get; }
    }
}
