using Ploc.Ploud.Library;
using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public sealed class ContactDetailModel : ContactModel
    {
        public ContactDetailModel(Contact contact, IReadOnlyDictionary<string, string> countryNames)
            : base(contact, countryNames)
        {
            this.Contact = CellarValues.Text(contact.ContactName);
            this.Email = CellarValues.Text(contact.Email);
            this.Phone = CellarValues.Text(contact.Phone);
            this.MobilePhone = CellarValues.Text(contact.Mobile);
            this.Fax = CellarValues.Text(contact.Fax);
            this.Address1 = CellarValues.Text(contact.Address1);
            this.Address2 = CellarValues.Text(contact.Address2);
            this.PostalCode = CellarValues.Text(contact.PostalCode);
            this.City = CellarValues.Text(contact.City);
            this.Location = LocationModel.From(contact.Latitude, contact.Longitude);
            this.Comments = CellarValues.Text(contact.Comments);
        }

        public string Contact { get; }

        public string Email { get; }

        public string Phone { get; }

        public string MobilePhone { get; }

        public string Fax { get; }

        public string Address1 { get; }

        public string Address2 { get; }

        public string PostalCode { get; }

        public string City { get; }

        public LocationModel Location { get; }

        public string Comments { get; }
    }
}
