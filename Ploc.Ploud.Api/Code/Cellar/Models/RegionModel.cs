using Ploc.Ploud.Library;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed class RegionModel : CellarObjectModel
    {
        public RegionModel(Region region, IReadOnlyDictionary<string, string> countryNames)
            : base(region)
        {
            this.Country = ReferenceModel.From(region.Country, countryNames);
        }

        public ReferenceModel Country { get; }
    }
}
