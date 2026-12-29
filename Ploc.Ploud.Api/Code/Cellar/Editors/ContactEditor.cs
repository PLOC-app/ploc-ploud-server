using Ploc.Ploud.Library;
using System;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public abstract class ContactEditor<TContact, TLinked> : CellarEditor<TContact>
        where TContact : Contact, new()
        where TLinked : PloudObject, new()
    {
        private const string NameField = "name";

        protected abstract string LinkedColumn { get; }

        protected abstract void Unlink(TLinked linkedObject);

        protected override async Task ReadAsync(CellarChanges changes, CellarFields fields, TContact contact, bool isNew)
        {
            fields.RequiredText(NameField, MaxTitleLength, value => contact.Name = value);

            if (isNew && contact.Name == null)
            {
                throw fields.Invalid(NameField);
            }

            contact.Country = await ReadReferenceAsync<Country>(changes, fields, "country", contact.Country);
            fields.Text("website", MaxTitleLength, value => contact.Website = value);
            fields.Text("contact", MaxTitleLength, value => contact.ContactName = value);
            fields.Text("email", MaxTitleLength, value => contact.Email = value);
            fields.Text("phone", MaxTitleLength, value => contact.Phone = value);
            fields.Text("mobilePhone", MaxTitleLength, value => contact.Mobile = value);
            fields.Text("fax", MaxTitleLength, value => contact.Fax = value);
            fields.Text("address1", MaxTitleLength, value => contact.Address1 = value);
            fields.Text("address2", MaxTitleLength, value => contact.Address2 = value);
            fields.Text("postalCode", MaxTitleLength, value => contact.PostalCode = value);
            fields.Text("city", MaxTitleLength, value => contact.City = value);
            fields.Text("comments", MaxTextLength, value => contact.Comments = value);
            ReadLocation(fields, (latitude, longitude) => (contact.Latitude, contact.Longitude) = (latitude, longitude));
        }

        protected override async Task OnDeletingAsync(CellarChanges changes, TContact contact)
        {
            string[] identifiers = { contact.Identifier };

            foreach (TLinked linkedObject in await changes.Reader.GetAllAsync<TLinked>(this.LinkedColumn, identifiers, Array.Empty<CellarOrder>()))
            {
                this.Unlink(linkedObject);
                await changes.UpdateAsync(linkedObject);
            }

            await DeleteDocumentsAsync<TContact>(changes, identifiers);
        }
    }
}
