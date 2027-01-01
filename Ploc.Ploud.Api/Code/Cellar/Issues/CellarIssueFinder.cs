using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Ploc.Ploud.Api
{
    public sealed class CellarIssueFinder
    {
        public const string GlobalParameterType = "globalParameter";

        private const int FolderDocumentType = 12;

        private const string ImageContentType = "image/";

        private const string FieldDetail = "field";

        private static readonly TimeSpan ClockTolerance = TimeSpan.FromDays(1);

        private readonly CellarSnapshot snapshot;
        private readonly IReadOnlyDictionary<string, string> colorNames;
        private readonly long maxTimestamp;
        private readonly List<CellarIssueModel> issues = new List<CellarIssueModel>();

        public CellarIssueFinder(CellarSnapshot snapshot, DateTimeOffset now)
        {
            this.snapshot = snapshot;
            this.colorNames = snapshot.Get<Color>().ToDictionary(color => color.Identifier, color => color.Name, StringComparer.Ordinal);
            this.maxTimestamp = now.Add(ClockTolerance).ToUnixTimeMilliseconds();
        }

        public IReadOnlyList<CellarIssueModel> Find()
        {
            this.CheckObjects();
            this.CheckStocks();
            this.CheckReferences();
            this.CheckPlaces();
            this.CheckImages();
            this.CheckDocuments();
            this.CheckRackItems();
            this.CheckValues();
            this.CheckUnusedObjects();

            return this.issues;
        }

        private void CheckObjects()
        {
            foreach ((PloudObject ploudObject, IReadOnlyList<string> properties) in this.snapshot.UnreadableProperties)
            {
                this.Add(CellarIssueCodes.UnreadableObject, ploudObject, ("fields", properties.Select(JsonNamingPolicy.CamelCase.ConvertName).ToList()));
            }

            foreach (PloudObject ploudObject in this.snapshot.All)
            {
                if (this.snapshot.DeletedKeys.Contains((ploudObject.GetType(), ploudObject.Identifier)))
                {
                    this.Add(CellarIssueCodes.DeletedObject, ploudObject);
                }

                if (ploudObject.Timestamp > this.maxTimestamp)
                {
                    this.Add(CellarIssueCodes.FutureTimestamp, ploudObject, ("timestamp", ploudObject.Timestamp));
                }
            }

            foreach (IGrouping<(Type, string), PloudObject> group in this.snapshot.All.GroupBy(ploudObject => (ploudObject.GetType(), ploudObject.Identifier.ToUpperInvariant())).Where(group => group.Skip(1).Any()))
            {
                foreach (PloudObject ploudObject in group)
                {
                    this.Add(CellarIssueCodes.AmbiguousIdentifier, ploudObject, ("ids", group.Select(other => other.Identifier).Where(identifier => identifier != ploudObject.Identifier).ToList()));
                }
            }
        }

        private void CheckStocks()
        {
            ILookup<string, Order> orders = this.snapshot.Get<Order>().ToLookup(order => order.Wine, StringComparer.Ordinal);
            ILookup<string, RackItem> rackItems = this.snapshot.Get<RackItem>().ToLookup(rackItem => rackItem.Wine, StringComparer.Ordinal);

            foreach (Wine wine in this.snapshot.Get<Wine>())
            {
                if (wine.InventoryMode != 0)
                {
                    this.Add(CellarIssueCodes.UnsupportedInventoryMode, wine, ("inventoryMode", CellarEnums.InventoryMode(wine.InventoryMode)));
                }

                if (!this.snapshot.CanRead(wine, nameof(Wine.Bottles)))
                {
                    continue;
                }

                int racked = rackItems[wine.Identifier].Count();

                if (wine.Bottles < racked || wine.Bottles < 0)
                {
                    this.Add(CellarIssueCodes.InvalidStock, wine, ("bottles", wine.Bottles), ("racked", racked));

                    continue;
                }

                List<Order> wineOrders = orders[wine.Identifier].ToList();
                long purchases = wineOrders.Sum(order => (long)order.Purchases);
                long consumptions = wineOrders.Sum(order => (long)order.Consumptions);
                long expected = Math.Max(racked, purchases - consumptions);

                if (wineOrders.Count > 0 && wine.Bottles != expected && wineOrders.All(order => this.snapshot.CanRead(order, nameof(Order.Purchases), nameof(Order.Consumptions))))
                {
                    this.Add(CellarIssueCodes.StockMismatch, wine, ("actual", wine.Bottles), ("expected", expected), ("purchases", purchases), ("consumptions", consumptions), ("racked", racked));
                }
            }
        }

        private void CheckReferences()
        {
            foreach (Wine wine in this.snapshot.Get<Wine>())
            {
                this.CheckReference<Country>(wine, "country", wine.Country);
                this.CheckReference<Region>(wine, "region", wine.Region);
                this.CheckReference<Appellation>(wine, "appellation", wine.Appellation);
                this.CheckReference<Classification>(wine, "classification", wine.Classification);
                this.CheckReference<Color>(wine, "color", wine.Color);
                this.CheckReference<BottleFormat>(wine, "bottleFormat", wine.BottleFormat);
                this.CheckReference<Owner>(wine, "owner", wine.Owner);
            }

            foreach (Order order in this.snapshot.Get<Order>())
            {
                this.CheckParent<Wine>(CellarIssueCodes.MissingParent, order, "wine", order.Wine);
                this.CheckReference<Vendor>(order, "vendor", order.Vendor);
            }

            foreach (RackItem rackItem in this.snapshot.Get<RackItem>())
            {
                this.CheckParent<Rack>(CellarIssueCodes.MissingParent, rackItem, "rack", rackItem.Rack);
                this.CheckReference<Wine>(rackItem, "wine", rackItem.Wine);
            }

            foreach (Contact contact in this.snapshot.Get<Owner>().Concat<Contact>(this.snapshot.Get<Vendor>()))
            {
                this.CheckReference<Country>(contact, "country", contact.Country);
            }

            foreach (TastingNotes tastingNotes in this.snapshot.Get<TastingNotes>())
            {
                this.CheckReference<Wine>(tastingNotes, "wine", tastingNotes.Wine);
            }

            foreach (Region region in this.snapshot.Get<Region>())
            {
                this.CheckParent<Country>(CellarIssueCodes.MissingCountry, region, "country", region.Country);
            }

            foreach (Appellation appellation in this.snapshot.Get<Appellation>())
            {
                this.CheckParent<Region>(CellarIssueCodes.MissingRegion, appellation, "region", appellation.Region);
            }

            HashSet<string> identifiers = this.snapshot.All.Select(ploudObject => ploudObject.Identifier).ToHashSet(StringComparer.Ordinal);

            foreach (Document document in this.snapshot.Get<Document>().Where(document => !string.IsNullOrWhiteSpace(document.Parent)))
            {
                bool isDefined = Enum.IsDefined((PloudObjectType)document.ParentType);

                if (!isDefined)
                {
                    this.Add(CellarIssueCodes.InvalidValue, document, (FieldDetail, "parent.type"), ("value", document.ParentType));
                }

                Type parentType = isDefined ? ((PloudObjectType)document.ParentType).GetAttribute<MappingToAttribute>()?.Type : null;

                if (this.snapshot.IsKnown(parentType))
                {
                    this.CheckReference(document, "parent", document.Parent, parentType);
                }
                else if (!identifiers.Contains(document.Parent))
                {
                    this.Add(CellarIssueCodes.BrokenReference, document, (FieldDetail, "parent"), ("id", document.Parent));
                }
            }
        }

        private void CheckPlaces()
        {
            Dictionary<string, string> regionCountries = this.snapshot.Get<Region>().ToDictionary(region => region.Identifier, region => region.Country, StringComparer.Ordinal);
            Dictionary<string, string> appellationRegions = this.snapshot.Get<Appellation>().ToDictionary(appellation => appellation.Identifier, appellation => appellation.Region, StringComparer.Ordinal);

            foreach (Wine wine in this.snapshot.Get<Wine>())
            {
                this.CheckPlace(CellarIssueCodes.MissingRegion, wine, "region", wine.Region, wine.Appellation, appellationRegions);
                this.CheckPlace(CellarIssueCodes.MissingCountry, wine, "country", wine.Country, wine.Region, regionCountries);
            }
        }

        private void CheckPlace(string missingCode, Wine wine, string field, string actual, string child, IReadOnlyDictionary<string, string> parents)
        {
            if (string.IsNullOrWhiteSpace(child))
            {
                return;
            }

            string expected = CellarValues.Text(parents.GetValueOrDefault(child));

            if (string.IsNullOrWhiteSpace(actual))
            {
                this.Add(missingCode, wine, (FieldDetail, field), ("expected", expected));
            }
            else if (expected != null && actual != expected)
            {
                this.Add(CellarIssueCodes.PlaceMismatch, wine, (FieldDetail, field), ("actual", actual), ("expected", expected));
            }
        }

        private void CheckImages()
        {
            Dictionary<string, Document> documents = this.snapshot.Get<Document>().ToDictionary(document => document.Identifier, StringComparer.Ordinal);

            foreach (Wine wine in this.snapshot.Get<Wine>())
            {
                this.CheckImage(documents, wine, "image", wine.Image);
                this.CheckImage(documents, wine, "coverImage", wine.CoverImage);
            }

            foreach (TastingNotes tastingNotes in this.snapshot.Get<TastingNotes>())
            {
                this.CheckImage(documents, tastingNotes, "image", tastingNotes.Image);
            }
        }

        private void CheckImage(IReadOnlyDictionary<string, Document> documents, PloudObject ploudObject, string field, string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier))
            {
                return;
            }

            string code = null;

            if (!documents.TryGetValue(identifier, out Document document))
            {
                code = CellarIssueCodes.MissingImage;
            }
            else if (!this.snapshot.DocumentsWithContent.Contains(identifier))
            {
                code = CellarIssueCodes.EmptyImage;
            }
            else if (document.Type != CellarEnums.ImageDocumentType && document.ContentType?.StartsWith(ImageContentType, StringComparison.OrdinalIgnoreCase) != true)
            {
                code = CellarIssueCodes.InvalidImage;
            }

            if (code != null)
            {
                this.Add(code, ploudObject, (FieldDetail, field), ("document", identifier));
            }
        }

        private void CheckDocuments()
        {
            HashSet<string> usedImages = this.snapshot.Get<Wine>().SelectMany(wine => new[] { wine.Image, wine.CoverImage })
                .Concat(this.snapshot.Get<TastingNotes>().Select(tastingNotes => tastingNotes.Image))
                .ToHashSet(StringComparer.Ordinal);

            foreach (Document document in this.snapshot.Get<Document>())
            {
                if (string.IsNullOrWhiteSpace(document.Parent)
                    && document.Type != FolderDocumentType
                    && !usedImages.Contains(document.Identifier)
                    && this.snapshot.CanRead(document, nameof(Document.Parent), nameof(Document.Type)))
                {
                    this.Add(CellarIssueCodes.MissingParent, document, (FieldDetail, "parent"));
                }

                if (document.Type != FolderDocumentType && !this.snapshot.DocumentsWithContent.Contains(document.Identifier))
                {
                    this.Add(CellarIssueCodes.EmptyDocument, document);
                }
            }
        }

        private void CheckRackItems()
        {
            Dictionary<string, Rack> racks = this.snapshot.Get<Rack>()
                .Where(rack => this.snapshot.CanRead(rack, nameof(Rack.Rows), nameof(Rack.Columns)))
                .ToDictionary(rack => rack.Identifier, StringComparer.Ordinal);

            foreach (RackItem rackItem in this.snapshot.Get<RackItem>().Where(rackItem => this.snapshot.CanRead(rackItem, nameof(RackItem.Row), nameof(RackItem.Column))))
            {
                if (racks.TryGetValue(rackItem.Rack ?? string.Empty, out Rack rack) && !rack.Contains(rackItem))
                {
                    this.Add(CellarIssueCodes.OutsideRack, rackItem, ("row", rackItem.Row), ("column", rackItem.Column), ("rows", rack.Rows), ("columns", rack.Columns));
                }
            }

            IEnumerable<IGrouping<(string, int, int), RackItem>> duplicatePositions = this.snapshot.Get<RackItem>()
                .Where(rackItem => racks.ContainsKey(rackItem.Rack ?? string.Empty) && !string.IsNullOrWhiteSpace(rackItem.Wine) && rackItem.Type != RackItemType.Box)
                .Where(rackItem => this.snapshot.CanRead(rackItem, nameof(RackItem.Row), nameof(RackItem.Column), nameof(RackItem.Type)))
                .GroupBy(rackItem => (rackItem.Rack, rackItem.Row, rackItem.Column))
                .Where(group => group.Skip(1).Any());

            foreach (IGrouping<(string, int, int), RackItem> group in duplicatePositions)
            {
                foreach (RackItem rackItem in group)
                {
                    this.Add(CellarIssueCodes.DuplicatePosition, rackItem, ("row", rackItem.Row), ("column", rackItem.Column), ("ids", group.Where(other => other != rackItem).Select(other => other.Identifier).ToList()));
                }
            }
        }

        private void CheckValues()
        {
            foreach (Wine wine in this.snapshot.Get<Wine>())
            {
                if (string.IsNullOrWhiteSpace(wine.Name) && this.snapshot.CanRead(wine, nameof(Wine.Name)))
                {
                    this.Add(CellarIssueCodes.MissingName, wine);
                }

                this.CheckValue(wine, "vintage", wine.Vintage, 0, WineEditor.MaxYear);
                this.CheckValue(wine, "note", wine.Note, 0, WineEditor.MaxNote);
                this.CheckValue(wine, "estimatePrice", wine.EstimatePrice, 0, WineEditor.MaxPrice);
                this.CheckValue(wine, "degree", wine.Degree, 0, WineEditor.MaxDegree);
                this.CheckLocation(wine, wine.Latitude, wine.Longitude);
                this.CheckPeriod(wine, "drinkPeriod", wine.DrinkPeriodFrom, wine.DrinkPeriodTo, WineEditor.MaxYear);
                this.CheckPeriod(wine, "apogee", wine.ApogeePeriodFrom, wine.ApogeePeriodTo, WineEditor.MaxYear);
                this.CheckPeriod(wine, "service", wine.TemperatureFrom, wine.TemperatureTo, WineEditor.MaxTemperature);
            }

            foreach (Order order in this.snapshot.Get<Order>())
            {
                if (order.Purchases == 0 && order.Consumptions == 0 && this.snapshot.CanRead(order, nameof(Order.Purchases), nameof(Order.Consumptions)))
                {
                    this.Add(CellarIssueCodes.EmptyOrder, order);
                }

                this.CheckValue(order, "purchases", order.Purchases, 0, OrderEditor.MaxBottles);
                this.CheckValue(order, "consumptions", order.Consumptions, 0, OrderEditor.MaxBottles);
                this.CheckValue(order, "unitPrice", order.UnitPrice, 0, OrderEditor.MaxPrice);

                if (!string.IsNullOrWhiteSpace(order.Currency) && !CellarValues.IsCurrency(order.Currency.Trim().ToUpperInvariant()))
                {
                    this.Add(CellarIssueCodes.InvalidValue, order, (FieldDetail, "currency"), ("value", order.Currency));
                }
            }

            foreach (TastingNotes tastingNotes in this.snapshot.Get<TastingNotes>())
            {
                this.CheckValue(tastingNotes, "note", tastingNotes.Note, 0, WineEditor.MaxNote);
                this.CheckValue(tastingNotes, "vintage", tastingNotes.Vintage, 0, WineEditor.MaxYear);
                this.CheckLocation(tastingNotes, tastingNotes.Latitude, tastingNotes.Longitude);
            }

            foreach (Rack rack in this.snapshot.Get<Rack>())
            {
                this.CheckValue(rack, "rows", rack.Rows, 0, int.MaxValue);
                this.CheckValue(rack, "columns", rack.Columns, 0, int.MaxValue);
            }
        }

        private void CheckLocation(PloudObject ploudObject, double latitude, double longitude)
        {
            this.CheckValue(ploudObject, "location.latitude", latitude, -WineEditor.MaxLatitude, WineEditor.MaxLatitude);
            this.CheckValue(ploudObject, "location.longitude", longitude, -WineEditor.MaxLongitude, WineEditor.MaxLongitude);
        }

        private void CheckPeriod<T>(PloudObject ploudObject, string field, T from, T to, double maxValue) where T : struct, IConvertible, IComparable<T>
        {
            bool isValid = this.CheckValue(ploudObject, string.Concat(field, ".from"), from, 0, maxValue) & this.CheckValue(ploudObject, string.Concat(field, ".to"), to, 0, maxValue);

            if (isValid && from.CompareTo(default) != 0 && to.CompareTo(default) != 0 && from.CompareTo(to) > 0)
            {
                this.Add(CellarIssueCodes.ReversedPeriod, ploudObject, (FieldDetail, field), ("from", from), ("to", to));
            }
        }

        private bool CheckValue<T>(PloudObject ploudObject, string field, T value, double minValue, double maxValue) where T : struct, IConvertible
        {
            double number = value.ToDouble(null);

            if (number >= minValue && number <= maxValue)
            {
                return true;
            }

            this.Add(CellarIssueCodes.InvalidValue, ploudObject, (FieldDetail, field), ("value", double.IsFinite(number) ? value : null));

            return false;
        }

        private void CheckUnusedObjects()
        {
            HashSet<string> usedAppellations = this.snapshot.Get<Wine>().Select(wine => wine.Appellation).ToHashSet(StringComparer.Ordinal);
            HashSet<string> usedRegions = this.snapshot.Get<Wine>().Select(wine => wine.Region)
                .Concat(this.snapshot.Get<Appellation>().Where(appellation => usedAppellations.Contains(appellation.Identifier)).Select(appellation => appellation.Region))
                .ToHashSet(StringComparer.Ordinal);
            HashSet<string> usedVendors = this.snapshot.Get<Order>().Select(order => order.Vendor).ToHashSet(StringComparer.Ordinal);

            this.CheckUnused(this.snapshot.Get<Appellation>(), usedAppellations);
            this.CheckUnused(this.snapshot.Get<Region>(), usedRegions);
            this.CheckUnused(this.snapshot.Get<Vendor>(), usedVendors);
        }

        private void CheckUnused(IEnumerable<PloudObject> ploudObjects, IReadOnlySet<string> usedIdentifiers)
        {
            foreach (PloudObject ploudObject in ploudObjects.Where(ploudObject => !string.IsNullOrEmpty(ploudObject.DeviceIdentifier) && !usedIdentifiers.Contains(ploudObject.Identifier)))
            {
                this.Add(CellarIssueCodes.Unused, ploudObject);
            }
        }

        private void CheckParent<T>(string missingCode, PloudObject ploudObject, string field, string identifier) where T : PloudObject
        {
            if (string.IsNullOrWhiteSpace(identifier))
            {
                this.Add(missingCode, ploudObject, (FieldDetail, field));
            }
            else
            {
                this.CheckReference<T>(ploudObject, field, identifier);
            }
        }

        private void CheckReference<T>(PloudObject ploudObject, string field, string identifier) where T : PloudObject
        {
            this.CheckReference(ploudObject, field, identifier, typeof(T));
        }

        private void CheckReference(PloudObject ploudObject, string field, string identifier, Type type)
        {
            if (!string.IsNullOrWhiteSpace(identifier) && !this.snapshot.Contains(type, identifier))
            {
                this.Add(CellarIssueCodes.BrokenReference, ploudObject, (FieldDetail, field), ("id", identifier));
            }
        }

        private void Add(string code, PloudObject ploudObject, params (string Name, object Value)[] details)
        {
            string type = ploudObject is GlobalParameter ? GlobalParameterType : CellarResources.Get(ploudObject.GetType()).SingularName;
            Wine wine = ploudObject as Wine;
            CellarIssueObjectModel model = new CellarIssueObjectModel(type, ploudObject.Identifier, CellarValues.Text(ploudObject.Name))
            {
                Vintage = CellarValues.Number(wine?.Vintage ?? 0),
                Color = ReferenceModel.From(CellarValues.Text(wine?.Color), this.colorNames)
            };

            this.issues.Add(new CellarIssueModel(code, CellarIssueCodes.SeverityByCode[code], model, details.Length == 0 ? null : details.ToDictionary(detail => detail.Name, detail => detail.Value)));
        }
    }
}
