using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public sealed class AppellationModel : CellarObjectModel
    {
        public AppellationModel(Appellation appellation)
            : base(appellation)
        {
        }

        public ReferenceModel Region { get; init; }

        public ReferenceModel Country { get; init; }
    }
}
