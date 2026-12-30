using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class RegionEditor : ListItemEditor<Region>
    {
        private const string RegionColumn = "region";

        public static async Task DeleteAllAsync(CellarChanges changes, string country)
        {
            IReadOnlyList<Region> regions = await changes.Reader.GetAllAsync<Region>(ParentColumn, new[] { country }, Array.Empty<CellarOrder>());
            string[] identifiers = regions.Select(region => region.Identifier).ToArray();
            await WineEditor.ClearPlacesAsync(changes, country, identifiers, await AppellationEditor.DeleteAllAsync(changes, identifiers));
            await DeleteDocumentsAsync<Region>(changes, identifiers);

            foreach (Region region in regions)
            {
                await changes.DeleteAsync(region);
            }
        }

        protected override async Task ReadAsync(CellarChanges changes, CellarFields fields, Region region, bool isNew)
        {
            await base.ReadAsync(changes, fields, region, isNew);
            region.Country = await ReadParentAsync<Country>(changes, fields, "country", region.Country, isNew);
        }

        protected override async Task SaveAsync(CellarChanges changes, CellarFields fields, Region region)
        {
            string currentCountry = region.Country;
            await base.SaveAsync(changes, fields, region);

            if (region.Country != currentCountry)
            {
                await UpdateLinkedAsync<Wine>(changes, RegionColumn, new[] { region.Identifier }, wine => wine.Country = region.Country);
            }
        }

        protected override async Task OnDeletingAsync(CellarChanges changes, Region region)
        {
            string[] identifiers = { region.Identifier };
            await WineEditor.ClearPlacesAsync(changes, null, identifiers, await AppellationEditor.DeleteAllAsync(changes, identifiers));
            await base.OnDeletingAsync(changes, region);
        }
    }
}
