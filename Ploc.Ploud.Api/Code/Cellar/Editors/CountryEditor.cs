using Ploc.Ploud.Library;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class CountryEditor : ListItemEditor<Country>
    {
        private const string CountryColumn = "country";

        protected override async Task OnDeletingAsync(CellarChanges changes, Country country)
        {
            await RegionEditor.DeleteAllAsync(changes, country.Identifier);
            await UnlinkContactsAsync<Owner>(changes, country);
            await UnlinkContactsAsync<Vendor>(changes, country);
            await base.OnDeletingAsync(changes, country);
        }

        private static async Task UnlinkContactsAsync<TContact>(CellarChanges changes, Country country) where TContact : Contact, new()
        {
            IReadOnlyList<TContact> contacts = await changes.Reader.GetPartialAsync<TContact>(new[] { CountryColumn });
            IEnumerable<string> identifiers = contacts.Where(contact => contact.Country == country.Identifier).Select(contact => contact.Identifier);

            foreach (TContact contact in await changes.Reader.GetAllAsync<TContact>(identifiers))
            {
                contact.Country = null;
                await changes.UpdateAsync(contact);
            }
        }
    }
}
