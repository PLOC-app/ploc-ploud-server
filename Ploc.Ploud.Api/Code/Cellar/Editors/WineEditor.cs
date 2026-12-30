using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class WineEditor : CellarEditor<Wine>
    {
        private const int MaxLanguageLength = 10;

        public const int MaxYear = 9999;

        public const int MaxNote = 100;

        public const double MaxDegree = 100;

        public const double MaxTemperature = 100;

        public const double MaxPrice = 10000000;

        private const string CountryField = "country";

        private const string RegionField = "region";

        private const string AppellationField = "appellation";

        private const string WineColumn = "wine";

        public static async Task ClearPlacesAsync(CellarChanges changes, string country, IReadOnlyCollection<string> regions, IReadOnlyCollection<string> appellations)
        {
            IReadOnlyList<Wine> countryWines = await changes.Reader.GetAllAsync<Wine>(CountryField, new[] { country }, Array.Empty<CellarOrder>());
            IReadOnlyList<Wine> regionWines = await changes.Reader.GetAllAsync<Wine>(RegionField, regions, Array.Empty<CellarOrder>());
            IReadOnlyList<Wine> appellationWines = await changes.Reader.GetAllAsync<Wine>(AppellationField, appellations, Array.Empty<CellarOrder>());
            HashSet<string> deletedRegions = regions.ToHashSet(StringComparer.Ordinal);

            foreach (Wine wine in countryWines.Concat(regionWines).Concat(appellationWines).DistinctBy(wine => wine.Identifier))
            {
                bool isCountryDeleted = country != null && wine.Country == country;
                wine.Country = isCountryDeleted ? null : wine.Country;
                wine.Region = isCountryDeleted || deletedRegions.Contains(wine.Region ?? string.Empty) ? null : wine.Region;
                wine.Appellation = null;
                await changes.UpdateAsync(wine);
            }
        }

        protected override async Task ReadAsync(CellarChanges changes, CellarFields fields, Wine wine, bool isNew)
        {
            ReadName(fields, wine, isNew);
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
            fields.Range("drinkPeriod", 1, MaxYear, wine.DrinkPeriodFrom, wine.DrinkPeriodTo, (from, to) => (wine.DrinkPeriodFrom, wine.DrinkPeriodTo) = (from, to));
            fields.Range("apogee", 1, MaxYear, wine.ApogeePeriodFrom, wine.ApogeePeriodTo, (from, to) => (wine.ApogeePeriodFrom, wine.ApogeePeriodTo) = (from, to));
            fields.Range("service", 0d, MaxTemperature, wine.TemperatureFrom, wine.TemperatureTo, (from, to) => (wine.TemperatureFrom, wine.TemperatureTo) = ((float)from, (float)to));
            fields.Choices<Meals>("meals", CellarEnums.ParseMeal, values => wine.Meals = values.Aggregate(Meals.None, (meals, meal) => meals | meal));
            fields.Text("comments", MaxTextLength, value => wine.Comments = value);
            fields.Text("tags", MaxTextLength, value => wine.Tags = value);
            fields.Text("reference", MaxTitleLength, value => wine.Reference = value);
            fields.Text("language", MaxLanguageLength, value => wine.Language = value);
            ReadLocation(fields, (latitude, longitude) => (wine.Latitude, wine.Longitude) = (latitude, longitude));
        }

        protected override async Task OnDeletingAsync(CellarChanges changes, Wine wine)
        {
            string[] identifiers = { wine.Identifier };

            await UpdateLinkedAsync<RackItem>(changes, WineColumn, identifiers, rackItem => rackItem.Wine = null);

            foreach (Order order in await changes.Reader.GetAllAsync<Order>(WineColumn, identifiers, Array.Empty<CellarOrder>()))
            {
                await changes.DeleteAsync(order);
            }

            foreach (TastingNotes tastingNotes in await changes.Reader.GetAllAsync<TastingNotes>(WineColumn, identifiers, Array.Empty<CellarOrder>()))
            {
                await DeleteDocumentsAsync<TastingNotes>(changes, new[] { tastingNotes.Identifier });
                await changes.DeleteAsync(tastingNotes);
            }

            await DeleteDocumentsAsync<Wine>(changes, identifiers);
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
    }
}
