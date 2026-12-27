using Ploc.Ploud.Library;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public class ContactModel : CellarObjectModel
    {
        public ContactModel(Contact contact, IReadOnlyDictionary<string, string> countryNames)
            : base(contact)
        {
            this.Country = ReferenceModel.From(contact.Country, countryNames);
            this.Website = CellarValues.Text(contact.Website);
        }

        public ReferenceModel Country { get; }

        public string Website { get; }
    }
}
