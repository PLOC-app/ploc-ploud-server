using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class RegionResource : CellarResource<Region>
    {
        public override string Name => "regions";

        public override string SingularName => "region";

        public override IReadOnlyDictionary<string, Func<string, CellarCondition>> Filters { get; } = new Dictionary<string, Func<string, CellarCondition>>
        {
            ["country"] = CellarFilters.Identifier("parent")
        };

        protected override async Task<IReadOnlyList<object>> MapAsync(ICellarReader reader, IReadOnlyList<Region> regions, IReadOnlySet<string> includes)
        {
            IReadOnlyDictionary<string, string> countryNames = await reader.GetNamesAsync<Country>(regions.Select(region => region.Country));

            return regions.Select(region => new RegionModel(region, countryNames)).ToList();
        }
    }
}
