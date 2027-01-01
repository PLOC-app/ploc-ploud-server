using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class AppellationResource : CellarResource<Appellation>
    {
        public override string Name => "appellations";

        public override string SingularName => "appellation";

        public override IReadOnlyDictionary<string, Func<string, CellarCondition>> Filters { get; } = new Dictionary<string, Func<string, CellarCondition>>
        {
            ["region"] = CellarFilters.Identifier("parent"),
            ["country"] = CellarFilters.Related<Region>("parent", "parent")
        };

        protected override async Task<IReadOnlyList<object>> MapAsync(ICellarReader reader, IReadOnlyList<Appellation> appellations, IReadOnlySet<string> includes)
        {
            IReadOnlyList<Region> regions = await reader.GetAllAsync<Region>(appellations.Select(appellation => appellation.Region));
            IReadOnlyDictionary<string, string> regionNames = regions.ToDictionary(region => region.Identifier, region => region.Name);
            IReadOnlyDictionary<string, string> regionCountries = regions.ToDictionary(region => region.Identifier, region => region.Country);
            IReadOnlyDictionary<string, string> countryNames = await reader.GetNamesAsync<Country>(regionCountries.Values);

            return appellations.Select(appellation => new AppellationModel(appellation)
            {
                Region = ReferenceModel.From(appellation.Region, regionNames),
                Country = ReferenceModel.From(regionCountries.GetValueOrDefault(appellation.Region ?? string.Empty), countryNames)
            }).ToList();
        }
    }
}
