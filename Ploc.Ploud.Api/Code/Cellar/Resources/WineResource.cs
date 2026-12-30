using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class WineResource : CellarResource<Wine>
    {
        private const string RackItemsInclude = "rackItems";

        private const string OrdersInclude = "orders";

        private const string TastingNotesInclude = "tastingNotes";

        private const string DocumentsInclude = "documents";

        private const string WineColumn = "wine";

        public override string Name => "wines";

        public override string SingularName => "wine";

        public override IReadOnlyDictionary<string, Func<string, CellarCondition>> Filters { get; } = new Dictionary<string, Func<string, CellarCondition>>
        {
            ["inStock"] = CellarFilters.Positive("bottles")
        };

        public override StatsSource Stats => WineStats.Source;

        public override IReadOnlyList<string> SearchColumns { get; } = new[] { NameColumn, "cuvee" };

        public override IReadOnlySet<string> Includes { get; } = new HashSet<string> { RackItemsInclude, OrdersInclude, TastingNotesInclude, DocumentsInclude };

        public override bool HasTastingNotes(IReadOnlySet<string> includes)
        {
            return includes.Contains(TastingNotesInclude);
        }

        protected override Task<IReadOnlySet<string>> GetMatchesAsync(ICellarReader reader, StatsRequest request)
        {
            return WineStats.GetIdentifiersAsync(reader, request.Filters, request.Calendar.PhaseYear);
        }

        protected override async Task<IReadOnlyList<object>> MapAsync(ICellarReader reader, IReadOnlyList<Wine> wines, IReadOnlySet<string> includes)
        {
            IReadOnlyDictionary<string, string> countryNames = await reader.GetNamesAsync<Country>(wines.Select(wine => wine.Country));
            IReadOnlyDictionary<string, string> regionNames = await reader.GetNamesAsync<Region>(wines.Select(wine => wine.Region));
            IReadOnlyDictionary<string, string> appellationNames = await reader.GetNamesAsync<Appellation>(wines.Select(wine => wine.Appellation));
            IReadOnlyDictionary<string, string> classificationNames = await reader.GetNamesAsync<Classification>(wines.Select(wine => wine.Classification));
            IReadOnlyDictionary<string, string> colorNames = await reader.GetNamesAsync<Color>(wines.Select(wine => wine.Color));
            IReadOnlyDictionary<string, string> bottleFormatNames = await reader.GetNamesAsync<BottleFormat>(wines.Select(wine => wine.BottleFormat));
            IReadOnlyDictionary<string, string> ownerNames = await reader.GetNamesAsync<Owner>(wines.Select(wine => wine.Owner));
            string[] identifiers = wines.Select(wine => wine.Identifier).ToArray();
            ILookup<string, WineRackItemModel> rackItems = includes.Contains(RackItemsInclude) ? await GetRackItemsAsync(reader, identifiers) : null;
            ILookup<string, WineOrderModel> orders = includes.Contains(OrdersInclude) ? await GetOrdersAsync(reader, identifiers) : null;
            ILookup<string, WineTastingNotesModel> tastingNotes = includes.Contains(TastingNotesInclude) ? await GetTastingNotesAsync(reader, identifiers) : null;
            ILookup<string, WineDocumentModel> documents = includes.Contains(DocumentsInclude) ? await GetDocumentsAsync(reader, identifiers) : null;

            return wines.Select(wine => new WineModel(wine)
            {
                Country = ReferenceModel.From(wine.Country, countryNames),
                Region = ReferenceModel.From(wine.Region, regionNames),
                Appellation = ReferenceModel.From(wine.Appellation, appellationNames),
                Classification = ReferenceModel.From(wine.Classification, classificationNames),
                Color = ReferenceModel.From(wine.Color, colorNames),
                BottleFormat = ReferenceModel.From(wine.BottleFormat, bottleFormatNames),
                Owner = ReferenceModel.From(wine.Owner, ownerNames),
                RackItems = rackItems?[wine.Identifier].ToList(),
                Orders = orders?[wine.Identifier].ToList(),
                TastingNotes = tastingNotes?[wine.Identifier].ToList(),
                Documents = documents?[wine.Identifier].ToList()
            }).ToList();
        }

        private static async Task<ILookup<string, WineRackItemModel>> GetRackItemsAsync(ICellarReader reader, IReadOnlyList<string> identifiers)
        {
            IReadOnlyList<RackItem> rackItems = await reader.GetAllAsync<RackItem>(WineColumn, identifiers, new[] { new CellarOrder("rack"), new CellarOrder("row"), new CellarOrder("column") });
            IReadOnlyDictionary<string, Rack> racks = (await reader.GetAllAsync<Rack>(rackItems.Select(rackItem => rackItem.Rack))).ToDictionary(rack => rack.Identifier, StringComparer.Ordinal);

            return rackItems.ToLookup(
                rackItem => rackItem.Wine,
                rackItem => new WineRackItemModel(
                    rackItem.Identifier,
                    ReferenceModel.From(rackItem.Rack, racks),
                    rackItem.Row,
                    rackItem.Column,
                    RackCaptionModel.From(racks.GetValueOrDefault(rackItem.Rack ?? string.Empty), rackItem.Row, rackItem.Column),
                    CellarValues.Text(rackItem.Tags),
                    CellarValues.Text(rackItem.QrCode)));
        }

        private static async Task<ILookup<string, WineOrderModel>> GetOrdersAsync(ICellarReader reader, IReadOnlyList<string> identifiers)
        {
            IReadOnlyList<Order> orders = await reader.GetAllAsync<Order>(WineColumn, identifiers, new[] { new CellarOrder("date", true) });
            IReadOnlyDictionary<string, string> vendorNames = await reader.GetNamesAsync<Vendor>(orders.Select(order => order.Vendor));

            return orders.ToLookup(
                order => order.Wine,
                order => new WineOrderModel(
                    order.Identifier,
                    CellarValues.Date(order.When),
                    order.Purchases,
                    order.Consumptions,
                    CellarValues.Price(order.UnitPrice),
                    CellarValues.Amount(order.UnitPrice, order.Purchases),
                    CellarValues.Text(order.Currency),
                    CellarEnums.Occasion(order.Occasion),
                    ReferenceModel.From(order.Vendor, vendorNames),
                    CellarValues.Text(order.Comments),
                    order.Timestamp));
        }

        private static async Task<ILookup<string, WineTastingNotesModel>> GetTastingNotesAsync(ICellarReader reader, IReadOnlyList<string> identifiers)
        {
            IReadOnlyList<TastingNotes> tastingNotes = await reader.GetAllAsync<TastingNotes>(WineColumn, identifiers, new[] { new CellarOrder("date", true) });

            return tastingNotes.ToLookup(
                notes => notes.Wine,
                notes => new WineTastingNotesModel(
                    notes.Identifier,
                    CellarValues.Text(notes.Name),
                    CellarValues.Date(notes.When),
                    CellarValues.Number(notes.Note),
                    CellarValues.Number(notes.Vintage),
                    CellarEnums.Mood(notes.Mood),
                    TastingNotesColorModel.From(notes.Red, notes.Green, notes.Blue, notes.OcColor),
                    TastingNotesFields.Parse(notes.Fields).ToModel(),
                    ImageModel.From(notes.Image, notes.ImageWidth, notes.ImageHeight)));
        }

        private static async Task<ILookup<string, WineDocumentModel>> GetDocumentsAsync(ICellarReader reader, IReadOnlyList<string> identifiers)
        {
            IReadOnlyList<Document> documents = await reader.GetAllAsync<Document>("parent", identifiers, new[] { new CellarOrder("ordr"), new CellarOrder("tc") });

            return documents.ToLookup(
                document => document.Parent,
                document => new WineDocumentModel(
                    document.Identifier,
                    CellarEnums.DocumentType(document.Type),
                    document.Length,
                    CellarValues.Number(document.Width),
                    CellarValues.Number(document.Height),
                    CellarValues.Date(document.TimeCreated)));
        }
    }
}
