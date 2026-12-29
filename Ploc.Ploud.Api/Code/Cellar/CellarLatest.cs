using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public static class CellarLatest
    {
        private const int Count = 5;

        public static async Task<LatestModel> GetAsync(ICellarReader reader)
        {
            IReadOnlyList<Wine> wines = await GetLatestAsync<Wine>(reader, "tc");
            IReadOnlyList<Order> orders = await GetLatestAsync<Order>(reader, "date");
            IReadOnlyList<TastingNotes> tastingNotes = await GetLatestAsync<TastingNotes>(reader, "date");
            IReadOnlyDictionary<string, Wine> linkedWines = await GetByIdentifierAsync<Wine>(reader, orders.Select(order => order.Wine).Concat(tastingNotes.Select(notes => notes.Wine)));
            IReadOnlyDictionary<string, Color> colors = await GetByIdentifierAsync<Color>(reader, wines.Concat(linkedWines.Values).Select(wine => wine.Color));

            return new LatestModel(
                await MapWinesAsync(reader, wines, colors),
                orders.Select(order => MapOrder(order, linkedWines, colors)).ToList(),
                tastingNotes.Select(notes => MapTastingNotes(notes, linkedWines, colors)).ToList());
        }

        private static async Task<IReadOnlyList<LatestWineModel>> MapWinesAsync(ICellarReader reader, IReadOnlyList<Wine> wines, IReadOnlyDictionary<string, Color> colors)
        {
            IReadOnlyDictionary<string, string> countryNames = await reader.GetNamesAsync<Country>(wines.Select(wine => wine.Country));
            IReadOnlyDictionary<string, string> regionNames = await reader.GetNamesAsync<Region>(wines.Select(wine => wine.Region));
            IReadOnlyDictionary<string, string> appellationNames = await reader.GetNamesAsync<Appellation>(wines.Select(wine => wine.Appellation));
            IReadOnlyDictionary<string, string> classificationNames = await reader.GetNamesAsync<Classification>(wines.Select(wine => wine.Classification));
            IReadOnlyDictionary<string, string> bottleFormatNames = await reader.GetNamesAsync<BottleFormat>(wines.Select(wine => wine.BottleFormat));

            return wines
                .Select(wine => new LatestWineModel(
                    wine.Identifier,
                    CellarValues.Text(wine.Name),
                    CellarValues.Number(wine.Vintage),
                    LatestColorModel.From(wine.Color, colors),
                    ReferenceModel.From(wine.Country, countryNames),
                    ReferenceModel.From(wine.Region, regionNames),
                    ReferenceModel.From(wine.Appellation, appellationNames),
                    ReferenceModel.From(wine.Classification, classificationNames),
                    ReferenceModel.From(wine.BottleFormat, bottleFormatNames),
                    CellarValues.Text(wine.Grapes),
                    wine.Bottles,
                    CellarValues.Date(wine.TimeCreated)))
                .ToList();
        }

        private static LatestOrderModel MapOrder(Order order, IReadOnlyDictionary<string, Wine> wines, IReadOnlyDictionary<string, Color> colors)
        {
            return new LatestOrderModel(
                order.Identifier,
                CellarValues.Date(order.When),
                order.Purchases,
                order.Consumptions,
                CellarValues.Price(order.UnitPrice),
                CellarValues.Amount(order.UnitPrice, order.Purchases),
                CellarValues.Text(order.Currency),
                CellarEnums.Occasion(order.Occasion),
                CellarValues.Text(order.Comments),
                LatestWineReferenceModel.From(order.Wine, wines, colors));
        }

        private static LatestTastingNotesModel MapTastingNotes(TastingNotes notes, IReadOnlyDictionary<string, Wine> wines, IReadOnlyDictionary<string, Color> colors)
        {
            TastingNotesFields fields = TastingNotesFields.Parse(notes.Fields);

            return new LatestTastingNotesModel(
                notes.Identifier,
                CellarValues.Text(notes.Name),
                CellarValues.Number(notes.Vintage),
                CellarValues.Date(notes.When),
                CellarValues.Number(notes.Note),
                CellarEnums.Mood(notes.Mood),
                TastingNotesColorModel.From(notes.Red, notes.Green, notes.Blue, notes.OcColor),
                fields.Comments,
                fields.Place,
                fields.People,
                fields.Meals,
                LatestWineReferenceModel.From(notes.Wine, wines, colors));
        }

        private static async Task<IReadOnlyList<T>> GetLatestAsync<T>(ICellarReader reader, string dateColumn) where T : IPloudObject, new()
        {
            IReadOnlyList<CellarEntry> entries = await reader.GetEntriesAsync<T>(Array.Empty<CellarCondition>(), new[] { new CellarOrder(dateColumn, true) }, Array.Empty<string>());

            return await reader.GetAllAsync<T>(entries.Take(Count).Select(entry => entry.Identifier));
        }

        private static async Task<IReadOnlyDictionary<string, T>> GetByIdentifierAsync<T>(ICellarReader reader, IEnumerable<string> identifiers) where T : IPloudObject, new()
        {
            return (await reader.GetAllAsync<T>(identifiers)).ToDictionary(ploudObject => ploudObject.Identifier, StringComparer.Ordinal);
        }
    }
}
