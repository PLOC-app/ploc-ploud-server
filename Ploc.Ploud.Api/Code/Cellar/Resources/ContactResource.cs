using Ploc.Ploud.Library;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public abstract class ContactResource<T> : CellarResource<T> where T : Contact, new()
    {
        protected override async Task<IReadOnlyList<object>> MapAsync(ICellarReader reader, IReadOnlyList<T> contacts, IReadOnlySet<string> includes)
        {
            IReadOnlyDictionary<string, string> countryNames = await reader.GetNamesAsync<Country>(contacts.Select(contact => contact.Country));

            return contacts.Select(contact => new ContactModel(contact, countryNames)).ToList();
        }

        protected override async Task<object> MapDetailAsync(ICellarReader reader, T contact)
        {
            return new ContactDetailModel(contact, await reader.GetNamesAsync<Country>(new[] { contact.Country }));
        }
    }
}
