using Ploc.Ploud.Library;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class WineEditor : CellarEditor<Wine>
    {
        private const int MaxLanguageLength = 10;

        private const int MaxYear = 9999;

        private const int MaxNote = 100;

        private const double MaxDegree = 100;

        private const double MaxTemperature = 100;

        private const double MaxPrice = 10000000;

        private const double MaxLatitude = 90;

        private const double MaxLongitude = 180;

        private const string NameField = "name";

        private const string CountryField = "country";

        private const string RegionField = "region";

        private const string AppellationField = "appellation";

        private const string LatitudeField = "latitude";

        private const string LongitudeField = "longitude";

        private const string WineColumn = "wine";

        private const string ParentColumn = "parent";

        protected override async Task ReadAsync(CellarChanges changes, CellarFields fields, Wine wine, bool isNew)
        {
            fields.RequiredText(NameField, MaxTitleLength, value => wine.Name = value);

            if (isNew && wine.Name == null)
            {
                throw fields.Invalid(NameField);
            }

            await ReadPlaceAsync(changes, fields, wine);
            wine.Classification = await ReadReferenceAsync<Classification>(changes, fields, "classification", wine.Classification);
            wine.Color = await ReadReferenceAsync<Color>(changes, fields, "color", wine.Color);
            wine.BottleFormat = await ReadReferenceAsync<BottleFormat>(changes, fields, "bottleFormat", wine.BottleFormat);
            wine.Owner = await ReadReferenceAsync<Owner>(changes, fields, "owner", wine.Owner);
            fields.Text("cuvee", MaxTitleLength, value => wine.Cuvee = value);
            fields.Integer("vintage", 1, MaxYear, value => wine.Vintage = value);
            fields.Text("grapes", MaxTextLength, value => wine.Grapes = value);
            fields.Choice<int>("inventoryMode", CellarEnums.ParseInventoryMode, value => wine.InventoryMode = value);
            fields.Boolean("isFavorite", value => wine.Favorite = value);
            fields.Integer("note", 1, MaxNote, value => wine.Note = value);
            fields.Number("estimatePrice", 0, MaxPrice, value => wine.EstimatePrice = (float)value);
            fields.Number("degree", 0, MaxDegree, value => wine.Degree = (float)value);
            fields.Range("drinkPeriod", 1, MaxYear, (from, to) => (wine.DrinkPeriodFrom, wine.DrinkPeriodTo) = (from, to));
            fields.Range("apogee", 1, MaxYear, (from, to) => (wine.ApogeePeriodFrom, wine.ApogeePeriodTo) = (from, to));
            fields.Range("service", 0d, MaxTemperature, (from, to) => (wine.TemperatureFrom, wine.TemperatureTo) = ((float)from, (float)to));
            fields.Choices<Meals>("meals", CellarEnums.ParseMeal, values => wine.Meals = values.Aggregate(Meals.None, (meals, meal) => meals | meal));
            fields.Text("comments", MaxTextLength, value => wine.Comments = value);
            fields.Text("tags", MaxTextLength, value => wine.Tags = value);
            fields.Text("reference", MaxTitleLength, value => wine.Reference = value);
            fields.Text("language", MaxLanguageLength, value => wine.Language = value);
            fields.Object("location", () => (wine.Latitude, wine.Longitude) = (0, 0), location => ReadLocation(location, wine));
        }

        protected override async Task OnDeletingAsync(CellarChanges changes, Wine wine)
        {
            string[] identifiers = { wine.Identifier };

            foreach (RackItem rackItem in await changes.Reader.GetAllAsync<RackItem>(WineColumn, identifiers, Array.Empty<CellarOrder>()))
            {
                rackItem.Wine = null;
                await changes.UpdateAsync(rackItem);
            }

            foreach (Order order in await changes.Reader.GetAllAsync<Order>(WineColumn, identifiers, Array.Empty<CellarOrder>()))
            {
                await changes.DeleteAsync(order);
            }

            foreach (TastingNotes tastingNotes in await changes.Reader.GetAllAsync<TastingNotes>(WineColumn, identifiers, Array.Empty<CellarOrder>()))
            {
                await DeleteDocumentsAsync(changes, tastingNotes.Identifier);
                await changes.DeleteAsync(tastingNotes);
            }

            await DeleteDocumentsAsync(changes, wine.Identifier);
        }

        private static async Task DeleteDocumentsAsync(CellarChanges changes, string parent)
        {
            foreach (Document document in await changes.Reader.GetAllAsync<Document>(ParentColumn, new[] { parent }, Array.Empty<CellarOrder>()))
            {
                await changes.DeleteAsync(document);
            }
        }

        private static async Task ReadPlaceAsync(CellarChanges changes, CellarFields fields, Wine wine)
        {
            bool hasCountry = fields.Contains(CountryField);
            bool hasRegion = fields.Contains(RegionField);
            bool hasAppellation = fields.Contains(AppellationField);

            if (!hasCountry && !hasRegion && !hasAppellation)
            {
                return;
            }

            string country = await ReadReferenceAsync<Country>(changes, fields, CountryField, wine.Country);
            string region = await ReadReferenceAsync<Region>(changes, fields, RegionField, wine.Region);
            string appellation = await ReadReferenceAsync<Appellation>(changes, fields, AppellationField, wine.Appellation);
            string appellationRegion = CellarValues.Text((await changes.Reader.GetAsync<Appellation>(appellation))?.Region);

            if (hasAppellation && appellationRegion != null)
            {
                region = !hasRegion || region == appellationRegion ? appellationRegion : throw fields.Invalid(RegionField);
                hasRegion = true;
            }

            string regionCountry = CellarValues.Text((await changes.Reader.GetAsync<Region>(region))?.Country);

            if (hasRegion && regionCountry != null)
            {
                country = !hasCountry || country == regionCountry ? regionCountry : throw fields.Invalid(CountryField);
            }
            else if (hasCountry && !hasRegion && country != regionCountry)
            {
                region = null;
            }

            bool isUnchanged = country == wine.Country && region == wine.Region;
            wine.Country = country;
            wine.Region = region;
            wine.Appellation = hasAppellation || isUnchanged || (region != null && region == appellationRegion) ? appellation : null;
        }

        private static void ReadLocation(CellarFields fields, Wine wine)
        {
            if (!fields.Contains(LatitudeField))
            {
                throw fields.Invalid(LatitudeField);
            }

            if (!fields.Contains(LongitudeField))
            {
                throw fields.Invalid(LongitudeField);
            }

            fields.Number(LatitudeField, -MaxLatitude, MaxLatitude, value => wine.Latitude = value);
            fields.Number(LongitudeField, -MaxLongitude, MaxLongitude, value => wine.Longitude = value);
        }
    }
}
