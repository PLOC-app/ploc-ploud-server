using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class AppellationEditor : ListItemEditor<Appellation>
    {
        private const string AppellationColumn = "appellation";

        public static async Task<IReadOnlyCollection<string>> DeleteAllAsync(CellarChanges changes, IReadOnlyCollection<string> regions)
        {
            IReadOnlyList<Appellation> appellations = await changes.Reader.GetAllAsync<Appellation>(ParentColumn, regions, Array.Empty<CellarOrder>());
            string[] identifiers = appellations.Select(appellation => appellation.Identifier).ToArray();
            await DeleteDocumentsAsync<Appellation>(changes, identifiers);

            foreach (Appellation appellation in appellations)
            {
                await changes.DeleteAsync(appellation);
            }

            return identifiers;
        }

        protected override async Task ReadAsync(CellarChanges changes, CellarFields fields, Appellation appellation, bool isNew)
        {
            await base.ReadAsync(changes, fields, appellation, isNew);
            appellation.Region = await ReadParentAsync<Region>(changes, fields, "region", appellation.Region, isNew);
        }

        protected override async Task SaveAsync(CellarChanges changes, CellarFields fields, Appellation appellation)
        {
            string currentRegion = appellation.Region;
            await base.SaveAsync(changes, fields, appellation);

            if (appellation.Region == currentRegion)
            {
                return;
            }

            string country = CellarValues.Text((await changes.Reader.GetAsync<Region>(appellation.Region)).Country);
            await UpdateLinkedAsync<Wine>(changes, AppellationColumn, new[] { appellation.Identifier }, wine =>
            {
                wine.Region = appellation.Region;
                wine.Country = country ?? wine.Country;
            });
        }

        protected override async Task OnDeletingAsync(CellarChanges changes, Appellation appellation)
        {
            await UpdateLinkedAsync<Wine>(changes, AppellationColumn, new[] { appellation.Identifier }, wine => wine.Appellation = null);
            await base.OnDeletingAsync(changes, appellation);
        }
    }
}
